using Serilog;
using Shasec.Data;
using Shasec.Client;
using Shasec.Server.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.JwtBearer;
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

    // Add Entity Framework Core
    var environment = builder.Environment;
    if (environment.IsDevelopment())
    {
        // Use SQLite for development
        builder.Services.AddDbContext<ShasecDbContext>(options =>
            options.UseSqlite("Data Source=shasec.db"));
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

    // Add Blazor services
    builder.Services.AddRazorComponents()
        .AddInteractiveWebAssemblyComponents();

    var app = builder.Build();

    // Configure the HTTP request pipeline
    if (app.Environment.IsDevelopment())
    {
        app.UseWebAssemblyDebugging();
    }
    else
    {
        app.UseExceptionHandler("/Error");
        app.UseHsts();
    }

    app.UseHttpsRedirection();
    app.UseStaticFiles();
    app.UseCors("AllowAll");
    app.UseAuthentication();
    app.UseAuthorization();
    app.UseRouting();

    // Map API controllers
    app.MapControllers();

    // Map Blazor components
    app.MapRazorComponents<App>()
        .AddInteractiveWebAssemblyRenderMode();

    // Health check endpoint
    app.MapGet("/api/health", () => Results.Ok(new { status = "healthy" }))
        .WithName("HealthCheck");

    // Database initialization
    using (var scope = app.Services.CreateScope())
    {
        var dbContext = scope.ServiceProvider.GetRequiredService<ShasecDbContext>();
        dbContext.Database.Migrate();
        Log.Information("Database migration completed");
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
