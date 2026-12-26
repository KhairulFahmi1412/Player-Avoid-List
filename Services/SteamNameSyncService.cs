
using Microsoft.EntityFrameworkCore;
using PlayerAvoidList.Data;

namespace PlayerAvoidList.Services;

public class SteamNameSyncService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<SteamNameSyncService> _logger;
    private readonly SemaphoreSlim _syncLock = new(1, 1);

    public SteamNameSyncService(
        IServiceScopeFactory scopeFactory,
        ILogger<SteamNameSyncService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        _logger.LogInformation("Steam name sync service started.");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await SyncSteamNamesAsync(stoppingToken);
            }
            catch (OperationCanceledException)
                when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "An error occurred during Steam name synchronization.");
            }

            try
            {
                await Task.Delay(TimeSpan.FromHours(24), stoppingToken);
            }
            catch (OperationCanceledException)
                when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
        }
    }

    public async Task<int> SyncSteamNamesAsync(
        CancellationToken cancellationToken = default)
    {
        await _syncLock.WaitAsync(cancellationToken);

        try
        {
            using var scope = _scopeFactory.CreateScope();

            var context = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            var steamService = scope.ServiceProvider
                .GetRequiredService<SteamService>();

            var players = await context.Players
                .Where(p => !string.IsNullOrWhiteSpace(p.SteamProfileUrl))
                .ToListAsync(cancellationToken);

            _logger.LogInformation(
                "Found {Count} players with Steam profile URLs.",
                players.Count);

            int updatedCount = 0;

            foreach (var player in players)
            {
                cancellationToken.ThrowIfCancellationRequested();

                if (string.IsNullOrWhiteSpace(player.SteamId64))
                {
                    var steamId64 = await steamService.ResolveSteamId64Async(
                        player.SteamProfileUrl!);

                    if (string.IsNullOrWhiteSpace(steamId64))
                    {
                        _logger.LogWarning(
                            "Could not resolve SteamID64 for player ID {PlayerId}.",
                            player.Id);

                        continue;
                    }

                    player.SteamId64 = steamId64;

                    await context.SaveChangesAsync(cancellationToken);

                }

                var latestName = await steamService.GetLatestSteamNameAsync(
                    player.SteamId64!);

                if (string.IsNullOrWhiteSpace(latestName))
                {
                    _logger.LogWarning(
                        "Could not retrieve latest Steam name for player ID {PlayerId}.",
                        player.Id);

                    continue;
                }

                player.LatestSteamName = latestName;
                player.SteamNameLastUpdated = DateTime.UtcNow;

                await context.SaveChangesAsync(cancellationToken);

                updatedCount++;

                _logger.LogInformation(
                    "Updated Steam name for player ID {PlayerId}.",
                    player.Id);
            }


            _logger.LogInformation("Steam name synchronization completed.");
            return updatedCount;
        }
        finally
        {
            _syncLock.Release();
        }
    }
}
