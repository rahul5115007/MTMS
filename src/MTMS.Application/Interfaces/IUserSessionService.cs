
using MTMS.Domain.Entities;

namespace MTMS.Application.Interfaces;

public interface IUserSessionService
{
    Task<UserSession> CreateSessionAsync(
        string userId,
        Guid? familyId,
        string authenticationType,
        string loginMethod,
        DateTime expiresAtUtc,
        string? ipAddress,
        string? browser,
        string? operatingSystem,
        CancellationToken cancellationToken = default);

    Task<UserSession?> GetSessionAsync(
        Guid sessionId,
        CancellationToken cancellationToken = default);

    Task<UserSession?> GetActiveSessionByFamilyIdAsync(
        Guid familyId,
        CancellationToken cancellationToken = default);

    Task<bool> ValidateAndUpdateActivityAsync(
    Guid sessionId,
    string userId,
    TimeSpan inactivityTimeout,
    TimeSpan refreshInterval,
    CancellationToken cancellationToken = default);

    Task<bool> RevokeSessionAsync(
        Guid sessionId,
        string userId,
        CancellationToken cancellationToken = default);

    Task RevokeAllSessionsAsync(
        string userId,
        Guid? exceptSessionId = null,
        CancellationToken cancellationToken = default);

    Task<List<UserSession>> GetUserSessionsAsync(
    string userId,
    CancellationToken cancellationToken = default);
}
