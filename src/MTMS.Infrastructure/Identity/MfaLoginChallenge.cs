
namespace MTMS.Infrastructure.Identity;

public class MfaLoginChallenge
{
    public Guid Id { get; set; }

    public string UserId { get; set; } = string.Empty;

    // SHA-256 hash of the random challenge token.
    public string TokenHash { get; set; } = string.Empty;

    public DateTime CreatedAtUtc { get; set; }

    public DateTime ExpiresAtUtc { get; set; }

    public DateTime? ConsumedAtUtc { get; set; }

    public int FailedAttempts { get; set; }

    public int MaxAttempts { get; set; } = 5;
}
