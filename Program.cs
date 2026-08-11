using Serilog;
using Shasec.Data;
using Shasec.Client;
using Microsoft.EntityFrameworkCore;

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
