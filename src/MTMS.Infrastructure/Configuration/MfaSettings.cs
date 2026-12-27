namespace MTMS.Infrastructure.Configuration;

public class MfaSettings
{
    public string Issuer { get; set; } = "MTMS";

    public int ChallengeExpiryMinutes { get; set; } = 5;

    public int ChallengeMaxAttempts { get; set; } = 5;
}