namespace MTMS.API.DTOs;

public class RegenerateRecoveryCodesResponse
{
    public IReadOnlyList<string> RecoveryCodes { get; set; }
        = [];

    public int Count => RecoveryCodes.Count;
}