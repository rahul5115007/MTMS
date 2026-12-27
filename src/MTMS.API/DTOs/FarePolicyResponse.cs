
namespace MTMS.API.DTOs;

public class FarePolicyResponse
{
    public int Id { get; set; }

    public string PolicyName { get; set; } = string.Empty;

    public string FareProduct { get; set; } = string.Empty;

    public DateTime EffectiveFrom { get; set; }

    public DateTime? EffectiveTo { get; set; }

    public bool IsActive { get; set; }

    public int FareSlabCount { get; set; }
}
