
namespace MTMS.Infrastructure.Identity;

public class RefreshToken
{
    public Guid Id { get; set; }

    public string UserId { get; set; } = string.Empty;

    // SHA-256 hash of the original refresh token.
    public string TokenHash { get; set; } = string.Empty;

    // Groups rotated tokens belonging to one login session.
    public Guid FamilyId { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public DateTime ExpiresAtUtc { get; set; }

    public DateTime? RevokedAtUtc { get; set; }

    // Hash of the replacement token, if rotated.
    public string? ReplacedByTokenHash { get; set; }
}
