using Microsoft.EntityFrameworkCore;
using PlayerAvoidList.Data;

namespace PlayerAvoidList.Services;

public class SteamNameSyncService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<SteamNameSyncService> _logger;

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
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "An error occurred during Steam name synchronization.");
            }

            await Task.Delay(TimeSpan.FromHours(24), stoppingToken);
        }
    }

    private async Task SyncSteamNamesAsync(
        CancellationToken stoppingToken)
    {
        using var scope = _scopeFactory.CreateScope();

        var context = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        var steamService = scope.ServiceProvider
            .GetRequiredService<SteamService>();

        var players = await context.Players
            .Where(p => !string.IsNullOrWhiteSpace(p.SteamProfileUrl))
            .ToListAsync(stoppingToken);

        _logger.LogInformation(
            "Found {Count} players with Steam profile URLs.",
            players.Count);

        foreach (var player in players)
        {
            stoppingToken.ThrowIfCancellationRequested();

            // Resolve SteamID64 only if it hasn't been saved before.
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

                // Save the resolved ID even if the name lookup later fails.
                await context.SaveChangesAsync(stoppingToken);
            }

            // Retrieve the latest Steam persona name.
            var latestName = await steamService.GetLatestSteamNameAsync(
                player.SteamId64!);

            if (string.IsNullOrWhiteSpace(latestName))
            {
                _logger.LogWarning(
                    "Could not retrieve latest Steam name for player ID {PlayerId}.",
                    player.Id);

                continue;
            }

            // Update only when Steam returns a valid name.
            player.LatestSteamName = latestName;
            player.SteamNameLastUpdated = DateTime.UtcNow;

            await context.SaveChangesAsync(stoppingToken);

            _logger.LogInformation(
                "Updated Steam name for player ID {PlayerId}.",
                player.Id);
        }
    }
}