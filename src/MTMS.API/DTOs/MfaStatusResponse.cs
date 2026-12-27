namespace MTMS.API.DTOs;

public class MfaStatusResponse
{
    public bool Enabled { get; set; }

    public int RemainingRecoveryCodes { get; set; }
}