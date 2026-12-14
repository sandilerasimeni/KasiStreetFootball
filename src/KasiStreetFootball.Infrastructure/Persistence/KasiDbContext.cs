using KasiStreetFootball.Core.Domain;
using KasiStreetFootball.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace KasiStreetFootball.Infrastructure.Persistence;

public sealed class KasiDbContext(DbContextOptions<KasiDbContext> options)
    : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<Player> Players => Set<Player>();
    public DbSet<Team> Teams => Set<Team>();
    public DbSet<Match> Matches => Set<Match>();
    public DbSet<Venue> Venues => Set<Venue>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Team>(entity =>
        {
            entity.HasIndex(team => team.ShortName).IsUnique();
            entity.Property(team => team.Name).HasMaxLength(100).IsRequired();
            entity.Property(team => team.ShortName).HasMaxLength(5).IsRequired();
        });

        builder.Entity<Player>(entity =>
        {
            entity.HasIndex(player => new { player.TeamId, player.JerseyNumber }).IsUnique();
            entity.Property(player => player.FirstName).HasMaxLength(60).IsRequired();
            entity.Property(player => player.LastName).HasMaxLength(60).IsRequired();
            entity.Property(player => player.Position).HasMaxLength(30).IsRequired();
            entity.HasOne(player => player.Team)
                .WithMany(team => team.Players)
                .HasForeignKey(player => player.TeamId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Venue>(entity =>
        {
            entity.Property(venue => venue.Name).HasMaxLength(120).IsRequired();
            entity.Property(venue => venue.City).HasMaxLength(100).IsRequired();
        });

        builder.Entity<Match>(entity =>
        {
            entity.ToTable(table =>
            {
                table.HasCheckConstraint("CK_Matches_DifferentTeams", "[HomeTeamId] <> [AwayTeamId]");
                table.HasCheckConstraint("CK_Matches_NonNegativeScores", "[HomeScore] IS NULL OR [HomeScore] >= 0");
                table.HasCheckConstraint("CK_Matches_NonNegativeAwayScores", "[AwayScore] IS NULL OR [AwayScore] >= 0");
            });
            entity.HasOne(match => match.HomeTeam)
                .WithMany(team => team.HomeMatches)
                .HasForeignKey(match => match.HomeTeamId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(match => match.AwayTeam)
                .WithMany(team => team.AwayMatches)
                .HasForeignKey(match => match.AwayTeamId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(match => match.Venue)
                .WithMany(venue => venue.Matches)
                .HasForeignKey(match => match.VenueId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(match => new { match.Status, match.KickoffUtc });
        });
    }
}
