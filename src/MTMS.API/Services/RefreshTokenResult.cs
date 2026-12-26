
namespace MTMS.API.Services;

public record RefreshTokenResult(
    string Token,
    DateTime ExpiresAtUtc);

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
