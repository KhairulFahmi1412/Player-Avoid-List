
using System.ComponentModel.DataAnnotations;

namespace PlayerAvoidList.Models;

public class Player
{
    public int Id { get; set; }

    [StringLength(100)] //Put limit on the model via data annotations, this will apply to the db via migrations
    public string PlayerName { get; set; } = string.Empty;

    [StringLength(500)]
    public string? SteamProfileUrl { get; set; }

    [StringLength(20)]
    public string? SteamId64 { get; set; }

    [StringLength(100)]
    public string? LatestSteamName { get; set; }

    public DateTime? SteamNameLastUpdated { get; set; }

    [StringLength(2000)]
    public string? Notes { get; set; }

    public int GameId { get; set; }

    public Game? Game { get; set; } = null!; //nav property, uses GameID to let EF CORE access the game object

    public int? CreatedByUserId { get; set; }

    public PalUser? CreatedByUser { get; set; }
}