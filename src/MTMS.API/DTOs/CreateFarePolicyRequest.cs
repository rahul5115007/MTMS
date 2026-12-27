
using System.ComponentModel.DataAnnotations;

namespace MTMS.API.DTOs;

public class CreateFarePolicyRequest
{
    [Required]
    [StringLength(100)]
    public string PolicyName { get; set; } = string.Empty;

    [Required]
    [StringLength(30)]
    public string FareProduct { get; set; } = "Standard";

    public DateTime EffectiveFrom { get; set; }

    public DateTime? EffectiveTo { get; set; }

    public bool IsActive { get; set; } = true;
}
