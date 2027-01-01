
using Microsoft.EntityFrameworkCore;
using MTMS.Application.Interfaces;
using MTMS.Domain.Entities;
using MTMS.Infrastructure.Data;

namespace MTMS.Infrastructure.Services;

public class UserSessionService : IUserSessionService
{
    private readonly MTMSDbContext _context;

    public UserSessionService(MTMSDbContext context)
    {
        _context = context;
    }

    public async Task<UserSession> CreateSessionAsync(
        string userId,
        Guid? familyId,
        string authenticationType,
        string loginMethod,
        DateTime expiresAtUtc,
        string? ipAddress,
        string? browser,
        string? operatingSystem,
        CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;

        var session = new UserSession
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            FamilyId = familyId,
            AuthenticationType = authenticationType,
            LoginMethod = loginMethod,
            IpAddress = ipAddress,
            Browser = browser,
            OperatingSystem = operatingSystem,
            CreatedAtUtc = now,
            LastActivityAtUtc = now,
            ExpiresAtUtc = expiresAtUtc
        };

        _context.UserSessions.Add(session);

        await _context.SaveChangesAsync(cancellationToken);

        return session;
    }

    public async Task<UserSession?> GetSessionAsync(
        Guid sessionId,
        CancellationToken cancellationToken = default)
    {
        return await _context.UserSessions
            .AsNoTracking()
            .FirstOrDefaultAsync(
                session => session.Id == sessionId &&
                           session.RevokedAtUtc == null &&
                           session.ExpiresAtUtc > DateTime.UtcNow,
                cancellationToken);
    }

    public async Task<UserSession?> GetActiveSessionByFamilyIdAsync(
        Guid familyId,
        CancellationToken cancellationToken = default)
    {
        return await _context.UserSessions
            .AsNoTracking()
            .FirstOrDefaultAsync(
                session => session.FamilyId == familyId &&
                           session.RevokedAtUtc == null &&
                           session.ExpiresAtUtc > DateTime.UtcNow,
                cancellationToken);
    }

    public async Task<bool> ValidateAndUpdateActivityAsync(
        Guid sessionId,
        string userId,
        TimeSpan inactivityTimeout,
        TimeSpan refreshInterval,
        CancellationToken cancellationToken = default)
    {
        var session = await _context.UserSessions
            .FirstOrDefaultAsync(
                item => item.Id == sessionId &&
                        item.UserId == userId,
                cancellationToken);

        if (session == null || session.RevokedAtUtc != null)
            return false;

        var now = DateTime.UtcNow;

        if (session.ExpiresAtUtc <= now ||
            now - session.LastActivityAtUtc >= inactivityTimeout)
        {
            session.RevokedAtUtc = now;

            await _context.SaveChangesAsync(cancellationToken);

            return false;
        }

        if (now - session.LastActivityAtUtc >= refreshInterval)
        {
            session.LastActivityAtUtc = now;
            session.ExpiresAtUtc = now.Add(inactivityTimeout);

            await _context.SaveChangesAsync(cancellationToken);
        }

        return true;
    }

    public async Task<bool> RevokeSessionAsync(
        Guid sessionId,
        string userId,
        CancellationToken cancellationToken = default)
    {
        var session = await _context.UserSessions
            .FirstOrDefaultAsync(
                item => item.Id == sessionId &&
                        item.UserId == userId &&
                        item.RevokedAtUtc == null,
                cancellationToken);

        if (session == null)
            return false;

        session.RevokedAtUtc = DateTime.UtcNow;

        await _context.SaveChangesAsync(cancellationToken);

        return true;
    }

    public async Task RevokeAllSessionsAsync(
        string userId,
        Guid? exceptSessionId = null,
        CancellationToken cancellationToken = default)
    {
        var sessions = await _context.UserSessions
            .Where(session =>
                session.UserId == userId &&
                session.RevokedAtUtc == null &&
                (exceptSessionId == null ||
                 session.Id != exceptSessionId.Value))
            .ToListAsync(cancellationToken);

        var now = DateTime.UtcNow;

        foreach (var session in sessions)
        {
            session.RevokedAtUtc = now;
        }

        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<List<UserSession>> GetUserSessionsAsync(
        string userId,
        CancellationToken cancellationToken = default)
    {
        return await _context.UserSessions
            .AsNoTracking()
            .Where(session => session.UserId == userId)
            .OrderByDescending(session => session.CreatedAtUtc)
            .ToListAsync(cancellationToken);
    }
}
