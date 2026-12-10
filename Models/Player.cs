namespace PlayerAvoidList.Models;

public class Player
{
    public int Id { get; set; }

    public string PlayerName { get; set; } = string.Empty;

    public string? SteamProfileUrl { get; set; }

    public string? Notes { get; set; }

    public int GameId { get; set; }

    public Game? Game { get; set; } = null!; //nav property, uses GameID to let EF CORE access the game object
}