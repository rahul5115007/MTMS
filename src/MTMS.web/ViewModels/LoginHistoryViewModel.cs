namespace MTMS.Web.ViewModels;

public class LoginHistoryViewModel
{
    public DateTime LoginAtUtc { get; set; }

    public string? IpAddress { get; set; }

    public string? Browser { get; set; }

    public string? OperatingSystem { get; set; }

    public string LoginMethod { get; set; } = string.Empty;

    public bool IsSuccessful { get; set; }

    public string? FailureReason { get; set; }
}