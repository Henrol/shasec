using Serilog;
using Shasec.Data;
using Shasec.Client;
using Shasec.Server.Services;
using MudBlazor.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.IdentityModel.Tokens;
using System.Text;

// Configure Serilog logging
Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .WriteTo.Console()
    .CreateLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    // Add Serilog
    builder.Host.UseSerilog();

    // Add services
    builder.Services.AddCors(options =>
    {
        options.AddPolicy("AllowAll", policy =>
        {
            policy.AllowAnyOrigin()
                  .AllowAnyMethod()
                  .AllowAnyHeader();
        });
    });

    var sqliteDataDirectory = builder.Configuration["Sqlite:DataDirectory"] ?? ".";
    var dataProtectionKeysDirectory = builder.Configuration["DataProtection:KeysDirectory"]
        ?? Path.Combine(sqliteDataDirectory, "keys");
    Directory.CreateDirectory(dataProtectionKeysDirectory);

    builder.Services.AddDataProtection()
        .PersistKeysToFileSystem(new DirectoryInfo(dataProtectionKeysDirectory))
        .SetApplicationName("Shasec");

    // Add Entity Framework Core
    var environment = builder.Environment;
    if (environment.IsDevelopment())
    {
        // SQLite — use /app/data in container so the DB survives restarts via mounted volume
        var dbPath = Path.Combine(sqliteDataDirectory, "shasec.db");
        builder.Services.AddDbContext<ShasecDbContext>(options =>
            options.UseSqlite($"Data Source={dbPath}"));
    }
    else
    {
        // Use SQL Server for production
        var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
        builder.Services.AddDbContext<ShasecDbContext>(options =>
            options.UseSqlServer(connectionString));
    }

    // Add AutoMapper
    builder.Services.AddAutoMapper(typeof(Program));

    // JWT Authentication
    var jwtSecret = builder.Configuration["Jwt:Secret"];
    if (!string.IsNullOrEmpty(jwtSecret))
    {
        builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = builder.Configuration["Jwt:Issuer"] ?? "Shasec",
                    ValidAudience = builder.Configuration["Jwt:Audience"] ?? "Shasec",
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret))
                };
            });
        builder.Services.AddAuthorization();
    }

    // Application services
    builder.Services.AddScoped<JwtService>();
    builder.Services.AddHostedService<SecretCleanupService>();

    // Add Controllers
    builder.Services.AddControllers();

    builder.Services.AddRazorComponents()
        .AddInteractiveServerComponents();
    builder.Services.AddMudServices();
    // HttpClient used by pages in server pre-render pass (pre-render is disabled below)
    builder.Services.AddScoped(sp =>
        new HttpClient { BaseAddress = new Uri("http://localhost:8080") });

    var app = builder.Build();

    // Configure the HTTP request pipeline
    if (app.Environment.IsDevelopment())
    {
        app.UseWebAssemblyDebugging();
    }

    // Only redirect to HTTPS if a port is configured (not in plain-HTTP Docker setups)
    if (!string.IsNullOrEmpty(builder.Configuration["ASPNETCORE_HTTPS_PORT"]))
        app.UseHttpsRedirection();
    app.UseStaticFiles();
    app.UseCors("AllowAll");
    app.UseRouting();
    app.UseAuthentication();
    app.UseAuthorization();
    app.UseAntiforgery();

    // Map API controllers
    app.MapControllers();

    // Health check endpoint
    app.MapGet("/api/health", () => Results.Ok(new { status = "healthy" }))
        .WithName("HealthCheck");

    // Serve Blazor Web App — CSS is in App.razor <head> so icons are styled even when pre-rendered
    app.MapRazorComponents<App>()
        .AddInteractiveServerRenderMode();

    // Database initialization + admin seed
    using (var scope = app.Services.CreateScope())
    {
        var dbContext = scope.ServiceProvider.GetRequiredService<ShasecDbContext>();
        var config = scope.ServiceProvider.GetRequiredService<IConfiguration>();
        dbContext.Database.Migrate();
        Log.Information("Database migration completed");
        await SeedAdminAsync(dbContext, config);
    }

    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Application terminated unexpectedly");
}
finally
{
    await Log.CloseAndFlushAsync();
}

// Creates the initial admin account on first run if none exists.
// Credentials come from config (InitialAdmin:Username / InitialAdmin:Password).
static async Task SeedAdminAsync(ShasecDbContext db, IConfiguration config)
{
    if (db.Users.Any()) return;

    var username = config["InitialAdmin:Username"];
    var password = config["InitialAdmin:Password"];

    if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
    {
        Log.Warning("No users exist and InitialAdmin:Username/Password not configured — no admin seeded");
        return;
    }

    db.Users.Add(new Shasec.Data.Entities.User
    {
        Username = username,
        Email = config["InitialAdmin:Email"] ?? $"{username}@localhost",
        DisplayName = username,
        PasswordHash = Shasec.Common.Utilities.PasswordHasher.HashPassword(password),
        IsAdmin = true,
        IsActive = true,
        CreatedAt = DateTime.UtcNow
    });

    await db.SaveChangesAsync();
    Log.Information("Initial admin account '{Username}' created", username);
}
