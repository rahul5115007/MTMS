
namespace MTMS.API.DTOs;

public class FareRuleResponse
{
    public int Id { get; set; }

    public int FarePolicyId { get; set; }

    public string RuleCode { get; set; } = string.Empty;

    public string RuleName { get; set; } = string.Empty;

    public string? Description { get; set; }

    public decimal RuleValue { get; set; }

    public string RuleUnit { get; set; } = string.Empty;

    public bool IsActive { get; set; }
}
