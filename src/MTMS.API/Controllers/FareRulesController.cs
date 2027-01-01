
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

    [HttpGet("policy/{farePolicyId:int}")]
    public async Task<IActionResult> GetRulesByPolicy(
        int farePolicyId,
        CancellationToken cancellationToken)
    {
        if (farePolicyId <= 0)
        {
            return BadRequest(new
            {
                message = "A valid fare policy ID is required."
            });
        }

        var rules = await _fareRuleService.GetRulesByPolicyAsync(
            farePolicyId,
            cancellationToken);

        return Ok(rules.Select(MapToResponse).ToList());
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetRuleById(
        int id,
        CancellationToken cancellationToken)
    {
        if (id <= 0)
        {
            return BadRequest(new
            {
                message = "A valid fare rule ID is required."
            });
        }

        var rule = await _fareRuleService.GetRuleByIdAsync(
            id,
            cancellationToken);

        if (rule == null)
        {
            return NotFound(new
            {
                message = "Fare rule not found."
            });
        }

        return Ok(MapToResponse(rule));
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> CreateRule(
        [FromBody] CreateFareRuleRequest request,
        CancellationToken cancellationToken)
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
            await _fareRuleService.AddRuleAsync(
                rule,
                cancellationToken);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }

        var createdRule = await _fareRuleService.GetRuleByIdAsync(
            rule.Id,
            cancellationToken);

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

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> UpdateRule(
        int id,
        [FromBody] UpdateFareRuleRequest request,
        CancellationToken cancellationToken)
    {
        if (id <= 0)
        {
            return BadRequest(new
            {
                message = "A valid fare rule ID is required."
            });
        }

        var rule = new FareRule
        {
            Id = id,
            RuleCode = request.RuleCode,
            RuleName = request.RuleName,
            Description = request.Description,
            RuleValue = request.RuleValue,
            RuleUnit = request.RuleUnit,
            IsActive = request.IsActive
        };

        try
        {
            await _fareRuleService.UpdateRuleAsync(
                rule,
                cancellationToken);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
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

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteRule(
        int id,
        CancellationToken cancellationToken)
    {
        if (id <= 0)
        {
            return BadRequest(new
            {
                message = "A valid fare rule ID is required."
            });
        }

        try
        {
            await _fareRuleService.DeleteRuleAsync(
                id,
                cancellationToken);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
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
