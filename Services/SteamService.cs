using System.Text.Json;

namespace PlayerAvoidList.Services;

public class SteamService
{
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;
    private readonly ILogger<SteamService> _logger;

    public SteamService(
        HttpClient httpClient,
        IConfiguration configuration,
        ILogger<SteamService> logger)
    {
        _httpClient = httpClient;
        _configuration = configuration;
        _logger = logger;
    }

    private string? ApiKey =>
        Environment.GetEnvironmentVariable("STEAM_API_KEY");

    public async Task<string?> ResolveSteamId64Async(string profileUrl)
    {
        try
        {
            if (!Uri.TryCreate(profileUrl, UriKind.Absolute, out var uri))
                return null;

            if (!uri.Host.Equals("steamcommunity.com",
                    StringComparison.OrdinalIgnoreCase))
                return null;

            var segments = uri.AbsolutePath
                .Split('/', StringSplitOptions.RemoveEmptyEntries);

            if (segments.Length < 2)
                return null;

            // Already a SteamID64
            if (segments[0].Equals("profiles",
                    StringComparison.OrdinalIgnoreCase))
            {
                return segments[1];
            }

            // Custom profile URL
            if (!segments[0].Equals("id",
                    StringComparison.OrdinalIgnoreCase))
                return null;

            if (string.IsNullOrWhiteSpace(ApiKey))
                return null;

            var url =
                $"https://api.steampowered.com/ISteamUser/ResolveVanityURL/v1/" +
                $"?key={Uri.EscapeDataString(ApiKey)}" +
                $"&vanityurl={Uri.EscapeDataString(segments[1])}";

            var response = await _httpClient.GetStringAsync(url);

            using var document = JsonDocument.Parse(response);

            var result = document.RootElement
                .GetProperty("response");

            if (result.GetProperty("success").GetInt32() != 1)
                return null;

            return result.GetProperty("steamid").GetString();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex,
                "Failed to resolve Steam profile URL.");

            return null;
        }
    }

    public async Task<string?> GetLatestSteamNameAsync(string steamId64)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(ApiKey))
                return null;

            var url =
                $"https://api.steampowered.com/ISteamUser/GetPlayerSummaries/v2/" +
                $"?key={Uri.EscapeDataString(ApiKey)}" +
                $"&steamids={Uri.EscapeDataString(steamId64)}";

            var response = await _httpClient.GetStringAsync(url);

            using var document = JsonDocument.Parse(response);

            var players = document.RootElement
                .GetProperty("response")
                .GetProperty("players");

            if (players.GetArrayLength() == 0)
                return null;

            return players[0]
                .GetProperty("personaname")
                .GetString();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex,
                "Failed to retrieve Steam player summary.");

            return null;
        }
    }
}