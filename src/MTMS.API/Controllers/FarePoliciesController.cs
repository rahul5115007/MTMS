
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

    // GET: api/v1/fare-policies
    [HttpGet]
    public async Task<IActionResult> GetAllPolicies()
    {
        var policies = await _farePolicyService.GetAllPoliciesAsync();

        var response = policies.Select(MapToResponse).ToList();

        return Ok(response);
    }

    // GET: api/v1/fare-policies/5
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetPolicyById(int id)
    {
        var policy = await _farePolicyService.GetPolicyByIdAsync(id);

        if (policy == null)
        {
            return NotFound(new
            {
                message = "Fare policy not found."
            });
        }

        return Ok(MapToResponse(policy));
    }

    // POST: api/v1/fare-policies
    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> CreatePolicy(
        [FromBody] CreateFarePolicyRequest request)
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
            await _farePolicyService.AddPolicyAsync(policy);
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }

        var createdPolicy =
            await _farePolicyService.GetPolicyByIdAsync(policy.Id);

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

    // PUT: api/v1/fare-policies/5
    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> UpdatePolicy(
        int id,
        [FromBody] UpdateFarePolicyRequest request)
    {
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
            await _farePolicyService.UpdatePolicyAsync(policy);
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

    // DELETE: api/v1/fare-policies/5
    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeactivatePolicy(int id)
    {
        try
        {
            await _farePolicyService.DeactivatePolicyAsync(id);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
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
