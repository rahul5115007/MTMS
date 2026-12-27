namespace MTMS.Infrastructure.Identity;

public class EmailOtp
{
    public Guid Id { get; set; }

    public string UserId { get; set; } = string.Empty;

    // HMAC-SHA256 hash of the generated OTP.
    public string OtpHash { get; set; } = string.Empty;

    public DateTime CreatedAtUtc { get; set; }

    public DateTime ExpiresAtUtc { get; set; }

    public DateTime? UsedAtUtc { get; set; }

    public DateTime? RevokedAtUtc { get; set; }

    public int FailedAttempts { get; set; }

    public int MaxAttempts { get; set; } = 5;
}