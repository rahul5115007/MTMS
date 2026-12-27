namespace MTMS.Infrastructure.Configuration;

public class EmailOtpSettings
{
    public int Length { get; set; } = 6;

    public int ExpiryMinutes { get; set; } = 5;

    public int MaxAttempts { get; set; } = 5;

    public int ResendCooldownSeconds { get; set; } = 60;

    public string HashingKey { get; set; } = string.Empty;
}