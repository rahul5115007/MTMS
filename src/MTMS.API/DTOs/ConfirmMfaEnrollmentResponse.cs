namespace MTMS.API.DTOs;

public class ConfirmMfaEnrollmentResponse
{
    public bool Enabled { get; set; }

    public IReadOnlyList<string> RecoveryCodes { get; set; }
        = [];
}