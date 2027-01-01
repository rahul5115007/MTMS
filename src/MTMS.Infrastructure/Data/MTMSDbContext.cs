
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

    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    public DbSet<EmailOtp> EmailOtps => Set<EmailOtp>();

    public DbSet<MfaLoginChallenge> MfaLoginChallenges
    => Set<MfaLoginChallenge>();

    public DbSet<UserLoginHistory> UserLoginHistories
    => Set<UserLoginHistory>();

    public DbSet<SecurityEvent> SecurityEvents => Set<SecurityEvent>();

    public DbSet<UserSession> UserSessions => Set<UserSession>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Configure ASP.NET Core Identity tables first.
        base.OnModelCreating(modelBuilder);

        // Unique station code.
        modelBuilder.Entity<Station>()
            .HasIndex(s => s.StationCode)
            .IsUnique();

        // Unique metro line code.
        modelBuilder.Entity<MetroLine>()
            .HasIndex(l => l.LineCode)
            .IsUnique();

        // Composite primary key.
        modelBuilder.Entity<StationLine>()
            .HasKey(sl => new { sl.StationId, sl.MetroLineId });

        // Station relationship.
        modelBuilder.Entity<StationLine>()
            .HasOne(sl => sl.Station)
            .WithMany(s => s.StationLines)
            .HasForeignKey(sl => sl.StationId);

        // Metro line relationship.
        modelBuilder.Entity<StationLine>()
            .HasOne(sl => sl.MetroLine)
            .WithMany(l => l.StationLines)
            .HasForeignKey(sl => sl.MetroLineId);

        // Fare policy and fare slabs.
        modelBuilder.Entity<FarePolicy>()
            .HasMany(fp => fp.FareSlabs)
            .WithOne(fs => fs.FarePolicy)
            .HasForeignKey(fs => fs.FarePolicyId)
            .OnDelete(DeleteBehavior.Cascade);

        // Fare rule relationship.
        modelBuilder.Entity<FareRule>()
            .HasOne(fr => fr.FarePolicy)
            .WithMany()
            .HasForeignKey(fr => fr.FarePolicyId)
            .OnDelete(DeleteBehavior.Cascade);

        // Unique fare rule code per policy.
        modelBuilder.Entity<FareRule>()
            .HasIndex(fr => new { fr.FarePolicyId, fr.RuleCode })
            .IsUnique();

        // Station route: origin.
        modelBuilder.Entity<StationRoute>()
            .HasOne(r => r.FromStation)
            .WithMany()
            .HasForeignKey(r => r.FromStationId)
            .OnDelete(DeleteBehavior.Restrict);

        // Station route: destination.
        modelBuilder.Entity<StationRoute>()
            .HasOne(r => r.ToStation)
            .WithMany()
            .HasForeignKey(r => r.ToStationId)
            .OnDelete(DeleteBehavior.Restrict);

        // Station route decimal precision.
        modelBuilder.Entity<StationRoute>()
            .Property(r => r.DistanceKm)
            .HasPrecision(18, 2);

        // Unique token number.
        modelBuilder.Entity<TokenTransaction>()
            .HasIndex(t => t.TokenNumber)
            .IsUnique();

        // Token fare precision.
        modelBuilder.Entity<TokenTransaction>()
            .Property(t => t.FareAmount)
            .HasPrecision(10, 2);

        // Token distance precision.
        modelBuilder.Entity<TokenTransaction>()
            .Property(t => t.DistanceKm)
            .HasPrecision(10, 2);

        // Token number configuration.
        modelBuilder.Entity<TokenTransaction>()
            .Property(t => t.TokenNumber)
            .IsRequired()
            .HasMaxLength(50);

        // Fare slab decimal precision.
        modelBuilder.Entity<FareSlab>(entity =>
        {
            entity.Property(f => f.MinimumDistanceKm)
                .HasPrecision(18, 2);

            entity.Property(f => f.MaximumDistanceKm)
                .HasPrecision(18, 2);

            entity.Property(f => f.WeekdayFare)
                .HasPrecision(18, 2);

            entity.Property(f => f.SundayHolidayFare)
                .HasPrecision(18, 2);
        });

        // Fare rule decimal precision.
        modelBuilder.Entity<FareRule>()
            .Property(f => f.RuleValue)
            .HasPrecision(18, 2);

        // Refresh token configuration.
        modelBuilder.Entity<RefreshToken>(entity =>
        {
            entity.HasKey(rt => rt.Id);

            entity.Property(rt => rt.UserId)
                .IsRequired()
                .HasMaxLength(450);

            entity.Property(rt => rt.TokenHash)
                .IsRequired()
                .HasMaxLength(64);

            entity.Property(rt => rt.ReplacedByTokenHash)
                .HasMaxLength(64);

            entity.HasIndex(rt => rt.TokenHash)
                .IsUnique();

            entity.HasIndex(rt => rt.FamilyId);

            entity.HasIndex(rt => rt.UserId);

            entity.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(rt => rt.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // Email OTP configuration.
        modelBuilder.Entity<EmailOtp>(entity =>
        {
            entity.HasKey(otp => otp.Id);

            entity.Property(otp => otp.UserId)
                .IsRequired()
                .HasMaxLength(450);

            entity.Property(otp => otp.OtpHash)
                .IsRequired()
                .HasMaxLength(64);

            entity.HasIndex(otp => otp.UserId);

            entity.HasIndex(otp => otp.ExpiresAtUtc);

            entity.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(otp => otp.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // MFA login challenge configuration.
        modelBuilder.Entity<MfaLoginChallenge>(entity =>
        {
            entity.HasKey(challenge => challenge.Id);

            entity.Property(challenge => challenge.UserId)
                .IsRequired()
                .HasMaxLength(450);

            entity.Property(challenge => challenge.TokenHash)
                .IsRequired()
                .HasMaxLength(64);

            entity.HasIndex(challenge => challenge.TokenHash)
                .IsUnique();

            entity.HasIndex(challenge => challenge.UserId);

            entity.HasIndex(challenge => challenge.ExpiresAtUtc);

            entity.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(challenge => challenge.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // User login history configuration.
        modelBuilder.Entity<UserLoginHistory>(entity =>
        {
            entity.HasKey(history => history.Id);

            entity.Property(history => history.UserId)
                .IsRequired()
                .HasMaxLength(450);

            entity.Property(history => history.Email)
                .IsRequired()
                .HasMaxLength(256);

            entity.Property(history => history.IpAddress)
                .HasMaxLength(45);

            entity.Property(history => history.Browser)
                .HasMaxLength(512);

            entity.Property(history => history.OperatingSystem)
                .HasMaxLength(256);

            entity.Property(history => history.LoginMethod)
                .IsRequired()
                .HasMaxLength(32);

            entity.Property(history => history.FailureReason)
                .HasMaxLength(256);

            entity.HasIndex(history => new
            {
                history.UserId,
                history.LoginAtUtc
            });

            entity.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(history => history.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<SecurityEvent>(entity =>
        {
            entity.HasKey(e => e.Id);

            entity.Property(e => e.UserId)
                .IsRequired()
                .HasMaxLength(450);

            entity.Property(e => e.Email)
                .IsRequired()
                .HasMaxLength(256);

            entity.Property(e => e.EventType)
                .IsRequired()
                .HasMaxLength(100);

            entity.Property(e => e.Description)
                .IsRequired()
                .HasMaxLength(1000);

            entity.Property(e => e.IpAddress)
                .HasMaxLength(45);

            entity.Property(e => e.Browser)
                .HasMaxLength(512);

            entity.Property(e => e.OperatingSystem)
                .HasMaxLength(256);

            entity.HasIndex(e => new
            {
                e.UserId,
                e.OccurredAtUtc
            });

            entity.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // User session configuration.
        modelBuilder.Entity<UserSession>(entity =>
        {
            entity.HasKey(session => session.Id);

            entity.Property(session => session.UserId)
                .IsRequired()
                .HasMaxLength(450);

            entity.Property(session => session.AuthenticationType)
                .IsRequired()
                .HasMaxLength(20);

            entity.Property(session => session.LoginMethod)
                .IsRequired()
                .HasMaxLength(32);

            entity.Property(session => session.IpAddress)
                .HasMaxLength(45);

            entity.Property(session => session.Browser)
                .HasMaxLength(512);

            entity.Property(session => session.OperatingSystem)
                .HasMaxLength(256);

            entity.HasIndex(session => session.UserId);

            entity.HasIndex(session => session.FamilyId);

            entity.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(session => session.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
