using EsportsArena.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace EsportsArena.Web.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Player> Players => Set<Player>();
    public DbSet<Team> Teams => Set<Team>();
    public DbSet<Tournament> Tournaments => Set<Tournament>();
    public DbSet<Match> Matches => Set<Match>();
    public DbSet<GamingStation> GamingStations => Set<GamingStation>();
    public DbSet<StationBooking> StationBookings => Set<StationBooking>();
    public DbSet<GearItem> GearItems => Set<GearItem>();
    public DbSet<GearLoan> GearLoans => Set<GearLoan>();
    public DbSet<Game> Games => Set<Game>();
    public DbSet<MaintenanceLog> MaintenanceLogs => Set<MaintenanceLog>();
    public DbSet<WorkerShift> WorkerShifts => Set<WorkerShift>();
    public DbSet<Announcement> Announcements => Set<Announcement>();
    public DbSet<TournamentRegistration> TournamentRegistrations => Set<TournamentRegistration>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Player>(entity =>
        {
            entity.HasIndex(p => p.Email).IsUnique();
            entity.HasOne(p => p.Team)
                  .WithMany(t => t.Players)
                  .HasForeignKey(p => p.TeamId)
                  .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<Team>(entity =>
        {
            entity.HasIndex(t => t.Tag).IsUnique();
        });

        modelBuilder.Entity<Match>(entity =>
        {
            entity.HasOne(m => m.Tournament)
                  .WithMany(t => t.Matches)
                  .HasForeignKey(m => m.TournamentId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(m => m.TeamA)
                  .WithMany(t => t.HomeMatches)
                  .HasForeignKey(m => m.TeamAId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(m => m.TeamB)
                  .WithMany(t => t.AwayMatches)
                  .HasForeignKey(m => m.TeamBId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<GamingStation>(entity =>
        {
            entity.HasIndex(s => s.StationCode).IsUnique();
        });

        modelBuilder.Entity<StationBooking>(entity =>
        {
            entity.HasOne(b => b.GamingStation)
                  .WithMany(s => s.Bookings)
                  .HasForeignKey(b => b.GamingStationId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(b => b.Player)
                  .WithMany(p => p.Bookings)
                  .HasForeignKey(b => b.PlayerId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<GearItem>(entity =>
        {
            entity.HasIndex(g => g.SerialCode).IsUnique();
        });

        modelBuilder.Entity<GearLoan>(entity =>
        {
            entity.HasOne(l => l.GearItem)
                  .WithMany(g => g.GearLoans)
                  .HasForeignKey(l => l.GearItemId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(l => l.Player)
                  .WithMany(p => p.GearLoans)
                  .HasForeignKey(l => l.PlayerId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<MaintenanceLog>(entity =>
        {
            entity.HasOne(m => m.GamingStation)
                  .WithMany(s => s.MaintenanceLogs)
                  .HasForeignKey(m => m.GamingStationId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<WorkerShift>(entity =>
        {
            entity.HasOne(w => w.Worker)
                  .WithMany(p => p.WorkerShifts)
                  .HasForeignKey(w => w.WorkerId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<TournamentRegistration>(entity =>
        {
            entity.HasIndex(r => new { r.TournamentId, r.TeamId }).IsUnique();
            entity.HasOne(r => r.Tournament)
                  .WithMany(t => t.Registrations)
                  .HasForeignKey(r => r.TournamentId)
                  .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(r => r.Team)
                  .WithMany(t => t.TournamentRegistrations)
                  .HasForeignKey(r => r.TeamId)
                  .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
