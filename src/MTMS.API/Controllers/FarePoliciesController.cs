
using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MTMS.API.DTOs;
using MTMS.Application.Interfaces;
using MTMS.Domain.Entities;

namespace MTMS.API.Controllers;

[ApiController]
[ApiVersion(1.0)]
[Route("api/v{version:apiVersion}/fare-policies")]
[Authorize(Roles = "Admin,Operator")]
public class FarePoliciesController : ControllerBase
{
    private readonly IFarePolicyService _farePolicyService;

    public FarePoliciesController(
        IFarePolicyService farePolicyService)
    {
        _farePolicyService = farePolicyService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAllPolicies(
        CancellationToken cancellationToken)
    {
        var policies = await _farePolicyService
            .GetAllPoliciesAsync(cancellationToken);

        var response = policies
            .Select(MapToResponse)
            .ToList();

        return Ok(response);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetPolicyById(
        int id,
        CancellationToken cancellationToken)
    {
        if (id <= 0)
        {
            return BadRequest(new
            {
                message = "A valid fare policy ID is required."
            });
        }

        var policy = await _farePolicyService
            .GetPolicyByIdAsync(id, cancellationToken);

        if (policy == null)
        {
            return NotFound(new
            {
                message = "Fare policy not found."
            });
        }

        return Ok(MapToResponse(policy));
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> CreatePolicy(
        [FromBody] CreateFarePolicyRequest request,
        CancellationToken cancellationToken)
    {
        var policy = new FarePolicy
        {
            PolicyName = request.PolicyName,
            FareProduct = request.FareProduct,
            EffectiveFrom = request.EffectiveFrom,
            EffectiveTo = request.EffectiveTo,
            IsActive = request.IsActive
        };

        try
        {
            await _farePolicyService.AddPolicyAsync(
                policy,
                cancellationToken);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }

        var createdPolicy = await _farePolicyService
            .GetPolicyByIdAsync(policy.Id, cancellationToken);

        if (createdPolicy == null)
        {
            return Problem(
                detail: "The fare policy was created but could not be retrieved.",
                statusCode: StatusCodes.Status500InternalServerError);
        }

        return CreatedAtAction(
            nameof(GetPolicyById),
            new { version = "1.0", id = createdPolicy.Id },
            MapToResponse(createdPolicy));
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> UpdatePolicy(
        int id,
        [FromBody] UpdateFarePolicyRequest request,
        CancellationToken cancellationToken)
    {
        if (id <= 0)
        {
            return BadRequest(new
            {
                message = "A valid fare policy ID is required."
            });
        }

        var policy = new FarePolicy
        {
            Id = id,
            PolicyName = request.PolicyName,
            FareProduct = request.FareProduct,
            EffectiveFrom = request.EffectiveFrom,
            EffectiveTo = request.EffectiveTo,
            IsActive = request.IsActive
        };

        try
        {
            await _farePolicyService.UpdatePolicyAsync(
                policy,
                cancellationToken);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }

        return NoContent();
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeactivatePolicy(
        int id,
        CancellationToken cancellationToken)
    {
        if (id <= 0)
        {
            return BadRequest(new
            {
                message = "A valid fare policy ID is required."
            });
        }

        try
        {
            await _farePolicyService.DeactivatePolicyAsync(
                id,
                cancellationToken);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }

        return NoContent();
    }

    private static FarePolicyResponse MapToResponse(
        FarePolicy policy)
    {
        return new FarePolicyResponse
        {
            Id = policy.Id,
            PolicyName = policy.PolicyName,
            FareProduct = policy.FareProduct,
            EffectiveFrom = policy.EffectiveFrom,
            EffectiveTo = policy.EffectiveTo,
            IsActive = policy.IsActive,
            FareSlabCount = policy.FareSlabs.Count
        };
    }
}
