using Microsoft.EntityFrameworkCore;
using PlayerAvoidList.Models;

namespace PlayerAvoidList.Data;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Game>().HasData(
            new Game { Id = 1, Name = "Dota 2" },
            new Game { Id = 2, Name = "Delta Force" }
        );

        modelBuilder.Entity<PalUser>()
            .HasIndex(u => new { u.Issuer, u.SsoSubject })
            .IsUnique();

        modelBuilder.Entity<Player>()
            .HasOne(p => p.CreatedByUser)
            .WithMany(u => u.PlayersAdded)
            .HasForeignKey(p => p.CreatedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }

    public DbSet<Player> Players { get; set; }
    public DbSet<Game> Games { get; set; }
    public DbSet<PalUser> PalUsers { get; set; }
}