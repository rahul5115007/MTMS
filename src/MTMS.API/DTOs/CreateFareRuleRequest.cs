
using System.ComponentModel.DataAnnotations;

namespace MTMS.API.DTOs;

public class CreateFareRuleRequest
{
    [Range(1, int.MaxValue)]
    public int FarePolicyId { get; set; }

    [Required]
    [StringLength(50)]
    public string RuleCode { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string RuleName { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Description { get; set; }

    [Range(typeof(decimal), "0", "100000")]
    public decimal RuleValue { get; set; }

    [Required]
    [StringLength(20)]
    public string RuleUnit { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;
}
