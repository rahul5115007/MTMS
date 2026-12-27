
using Asp.Versioning;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using MTMS.API.DTOs;
using MTMS.Application.Interfaces;
using MTMS.Domain.Entities;

namespace MTMS.API.Controllers;

[ApiController]
[ApiVersion(1.0)]
[Route("api/v{version:apiVersion}/fare-rules")]
[Authorize(Roles = "Admin,Operator")]
public class FareRulesController : ControllerBase
{
    private readonly IFareRuleService _fareRuleService;

    public FareRulesController(IFareRuleService fareRuleService)
    {
        _fareRuleService = fareRuleService;
    }

    // GET: api/v1/fare-rules/policy/2
    [HttpGet("policy/{farePolicyId:int}")]
    public async Task<IActionResult> GetRulesByPolicy(int farePolicyId)
    {
        if (farePolicyId <= 0)
        {
            return BadRequest(new
            {
                message = "A valid fare policy ID is required."
            });
        }

        var rules = await _fareRuleService.GetRulesByPolicyAsync(
            farePolicyId);

        var response = rules.Select(MapToResponse).ToList();

        return Ok(response);
    }

    // GET: api/v1/fare-rules/5
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetRuleById(int id)
    {
        var rule = await _fareRuleService.GetRuleByIdAsync(id);

        if (rule == null)
        {
            return NotFound(new
            {
                message = "Fare rule not found."
            });
        }

        return Ok(MapToResponse(rule));
    }

    // POST: api/v1/fare-rules
    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> CreateRule(
        [FromBody] CreateFareRuleRequest request)
    {
        var rule = new FareRule
        {
            FarePolicyId = request.FarePolicyId,
            RuleCode = request.RuleCode,
            RuleName = request.RuleName,
            Description = request.Description,
            RuleValue = request.RuleValue,
            RuleUnit = request.RuleUnit,
            IsActive = request.IsActive
        };

        try
        {
            await _fareRuleService.AddRuleAsync(rule);
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }

        var createdRule = await _fareRuleService.GetRuleByIdAsync(
            rule.Id);

        if (createdRule == null)
        {
            return Problem(
                detail: "The fare rule was created but could not be retrieved.",
                statusCode: StatusCodes.Status500InternalServerError);
        }

        return CreatedAtAction(
            nameof(GetRuleById),
            new { version = "1.0", id = createdRule.Id },
            MapToResponse(createdRule));
    }

    // PUT: api/v1/fare-rules/5
    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> UpdateRule(
        int id,
        [FromBody] UpdateFareRuleRequest request)
    {
        var existingRule = await _fareRuleService.GetRuleByIdAsync(id);

        if (existingRule == null)
        {
            return NotFound(new
            {
                message = "Fare rule not found."
            });
        }

        var rule = new FareRule
        {
            Id = id,
            FarePolicyId = existingRule.FarePolicyId,
            RuleCode = request.RuleCode,
            RuleName = request.RuleName,
            Description = request.Description,
            RuleValue = request.RuleValue,
            RuleUnit = request.RuleUnit,
            IsActive = request.IsActive
        };

        try
        {
            await _fareRuleService.UpdateRuleAsync(rule);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }

        return NoContent();
    }

    // DELETE: api/v1/fare-rules/5
    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteRule(int id)
    {
        try
        {
            await _fareRuleService.DeleteRuleAsync(id);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }

        return NoContent();
    }

    private static FareRuleResponse MapToResponse(FareRule rule)
    {
        return new FareRuleResponse
        {
            Id = rule.Id,
            FarePolicyId = rule.FarePolicyId,
            RuleCode = rule.RuleCode,
            RuleName = rule.RuleName,
            Description = rule.Description,
            RuleValue = rule.RuleValue,
            RuleUnit = rule.RuleUnit,
            IsActive = rule.IsActive
        };
    }
}
