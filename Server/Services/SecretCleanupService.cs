using Microsoft.Extensions.Hosting;
using Shasec.Data;
using Microsoft.EntityFrameworkCore;

namespace Shasec.Server.Services;

public class SecretCleanupService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<SecretCleanupService> _logger;
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(15);

    public SecretCleanupService(IServiceScopeFactory scopeFactory, ILogger<SecretCleanupService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Secret cleanup service started");

        while (!stoppingToken.IsCancellationRequested)
        {
            await CleanupExpiredSecrets();
            await Task.Delay(Interval, stoppingToken);
        }
    }

    private async Task CleanupExpiredSecrets()
    {
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ShasecDbContext>();

            var now = DateTime.UtcNow;
            var expired = await db.Secrets
                .Where(s => !s.IsExpired && s.ExpiresAt <= now)
                .ToListAsync();

            if (expired.Count == 0) return;

            foreach (var secret in expired)
            {
                secret.IsExpired = true;
                secret.DeletedAt = now;
                secret.DeleteReason = "Expired";
                // Zero out content to prevent data leakage even in DB
                secret.Content = string.Empty;
                secret.PasswordHash = null;
            }

            await db.SaveChangesAsync();
            _logger.LogInformation("Cleaned up {Count} expired secrets", expired.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during secret cleanup");
        }
    }
}
