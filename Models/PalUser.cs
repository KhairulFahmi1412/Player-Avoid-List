using System.ComponentModel.DataAnnotations;

namespace PlayerAvoidList.Models;

public class PalUser
{
    public int Id { get; set; }

    [Required]
    [StringLength(200)]
    public string SsoSubject { get; set; } = string.Empty;

    [Required]
    [StringLength(500)]
    public string Issuer { get; set; } = string.Empty;

    [StringLength(256)]
    public string? Email { get; set; }

    [StringLength(100)]
    public string? DisplayName { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<Player> PlayersAdded { get; set; } = new List<Player>();
}