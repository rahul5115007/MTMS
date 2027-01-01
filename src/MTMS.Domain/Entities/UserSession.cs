
namespace MTMS.Domain.Entities;

public class UserSession
{
    public Guid Id { get; set; }

    public string UserId { get; set; } = string.Empty;

    // Links API sessions to their refresh-token family.
    public Guid? FamilyId { get; set; }

    // API or MVC authentication.
    public string AuthenticationType { get; set; } = string.Empty;

    public string LoginMethod { get; set; } = string.Empty;

    public string? IpAddress { get; set; }

    public string? Browser { get; set; }

    public string? OperatingSystem { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public DateTime LastActivityAtUtc { get; set; }

    public DateTime ExpiresAtUtc { get; set; }

    public DateTime? RevokedAtUtc { get; set; }
}
