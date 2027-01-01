
namespace MTMS.API.Services;


public record RefreshTokenResult(
    string Token,
    DateTime ExpiresAtUtc,
    Guid FamilyId);

public enum RefreshTokenStatus
{
    Success,
    Invalid,
    ReuseDetected
}

public record RefreshTokenRotationResult(
    RefreshTokenStatus Status,
    string? UserId = null,
    RefreshTokenResult? NewToken = null);
