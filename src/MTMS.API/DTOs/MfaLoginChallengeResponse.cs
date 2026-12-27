namespace MTMS.API.DTOs;

public class MfaLoginChallengeResponse
{
    public bool MfaRequired { get; set; } = true;

    public string ChallengeToken { get; set; } = string.Empty;

    public DateTime ExpiresAtUtc { get; set; }

    public IReadOnlyList<string> AllowedMethods { get; set; }
        = ["AuthenticatorApp", "RecoveryCode"];
}