namespace MTMS.Web.ViewModels;

public class UserSessionViewModel
{
    public Guid Id { get; set; }

    public string AuthenticationType { get; set; } = string.Empty;

    public string LoginMethod { get; set; } = string.Empty;

    public string? IpAddress { get; set; }

    public string? Browser { get; set; }

    public string? OperatingSystem { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public DateTime LastActivityAtUtc { get; set; }

    public DateTime ExpiresAtUtc { get; set; }

    public bool IsCurrentSession { get; set; }
}