
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using MTMS.Domain.Entities;
using MTMS.Infrastructure.Identity;

namespace MTMS.Infrastructure.Data;

public class MTMSDbContext : IdentityDbContext<ApplicationUser>
{
    public MTMSDbContext(
        DbContextOptions<MTMSDbContext> options)
        : base(options)
    {
    }

    public DbSet<Station> Stations => Set<Station>();

    public DbSet<MetroLine> MetroLines => Set<MetroLine>();

    public DbSet<StationLine> StationLines => Set<StationLine>();

    public DbSet<FarePolicy> FarePolicies => Set<FarePolicy>();

    public DbSet<FareSlab> FareSlabs => Set<FareSlab>();

    public DbSet<FareRule> FareRules => Set<FareRule>();

    public DbSet<HolidayCalendar> HolidayCalendars { get; set; }

    public DbSet<StationRoute> StationRoutes { get; set; }

    public DbSet<TokenTransaction> TokenTransactions
        => Set<TokenTransaction>();

    public DbSet<GateValidationLog> GateValidationLogs
        => Set<GateValidationLog>();

    public DbSet<UserAuditLog> UserAuditLogs { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Configure ASP.NET Core Identity tables first
        base.OnModelCreating(modelBuilder);

        // Unique station code
        modelBuilder.Entity<Station>()
            .HasIndex(s => s.StationCode)
            .IsUnique();

        // Unique metro line code
        modelBuilder.Entity<MetroLine>()
            .HasIndex(l => l.LineCode)
            .IsUnique();

        // Composite primary key
        modelBuilder.Entity<StationLine>()
            .HasKey(sl => new { sl.StationId, sl.MetroLineId });

        // Station relationship
        modelBuilder.Entity<StationLine>()
            .HasOne(sl => sl.Station)
            .WithMany(s => s.StationLines)
            .HasForeignKey(sl => sl.StationId);

        // Metro line relationship
        modelBuilder.Entity<StationLine>()
            .HasOne(sl => sl.MetroLine)
            .WithMany(l => l.StationLines)
            .HasForeignKey(sl => sl.MetroLineId);

        // Fare policy and fare slabs
        modelBuilder.Entity<FarePolicy>()
            .HasMany(fp => fp.FareSlabs)
            .WithOne(fs => fs.FarePolicy)
            .HasForeignKey(fs => fs.FarePolicyId)
            .OnDelete(DeleteBehavior.Cascade);

        // Fare rule relationship
        modelBuilder.Entity<FareRule>()
            .HasOne(fr => fr.FarePolicy)
            .WithMany()
            .HasForeignKey(fr => fr.FarePolicyId)
            .OnDelete(DeleteBehavior.Cascade);

        // Unique fare rule code per policy
        modelBuilder.Entity<FareRule>()
            .HasIndex(fr => new { fr.FarePolicyId, fr.RuleCode })
            .IsUnique();

        // Station route: origin
        modelBuilder.Entity<StationRoute>()
            .HasOne(r => r.FromStation)
            .WithMany()
            .HasForeignKey(r => r.FromStationId)
            .OnDelete(DeleteBehavior.Restrict);

        // Station route: destination
        modelBuilder.Entity<StationRoute>()
            .HasOne(r => r.ToStation)
            .WithMany()
            .HasForeignKey(r => r.ToStationId)
            .OnDelete(DeleteBehavior.Restrict);

        // Unique token number
        modelBuilder.Entity<TokenTransaction>()
            .HasIndex(t => t.TokenNumber)
            .IsUnique();

        // Token fare precision
        modelBuilder.Entity<TokenTransaction>()
            .Property(t => t.FareAmount)
            .HasPrecision(10, 2);

        // Token distance precision
        modelBuilder.Entity<TokenTransaction>()
            .Property(t => t.DistanceKm)
            .HasPrecision(10, 2);

        // Token number configuration
        modelBuilder.Entity<TokenTransaction>()
            .Property(t => t.TokenNumber)
            .IsRequired()
            .HasMaxLength(50);
    }
}
