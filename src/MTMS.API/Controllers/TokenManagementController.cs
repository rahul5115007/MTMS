
using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MTMS.API.DTOs;
using MTMS.Application.Interfaces;

namespace MTMS.API.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/token-management")]
[Authorize(Roles = "Admin,Operator")]
public class TokenManagementController : ControllerBase
{
    private readonly ITokenManagementService _tokenManagementService;

    public TokenManagementController(
        ITokenManagementService tokenManagementService)
    {
        _tokenManagementService = tokenManagementService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(List<TokenManagementResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetAllTokens(
        [FromQuery] string? searchTerm)
    {
        var tokens = string.IsNullOrWhiteSpace(searchTerm)
            ? await _tokenManagementService.GetAllTokensAsync()
            : await _tokenManagementService.SearchTokensAsync(searchTerm);

        var response = tokens.Select(token =>
            new TokenManagementResponse
            {
                Id = token.Id,
                TokenNumber = token.TokenNumber,
                OriginStationId = token.OriginStationId,
                OriginStationName = token.OriginStationName,
                DestinationStationId = token.DestinationStationId,
                DestinationStationName = token.DestinationStationName,
                DistanceKm = token.DistanceKm,
                FareAmount = token.FareAmount,
                FareProduct = token.FareProduct,
                FarePolicyId = token.FarePolicyId,
                PolicyName = token.PolicyName,
                FareSlabId = token.FareSlabId,
                JourneyDate = token.JourneyDate,
                IssuedAt = token.IssuedAt,
                PaymentMethod = token.PaymentMethod,
                Status = token.Status,
                UsedAt = token.UsedAt
            }).ToList();

        return Ok(response);
    }

    [HttpGet("{tokenNumber}")]
    [ProducesResponseType(typeof(TokenManagementResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetTokenByNumber(
        string tokenNumber)
    {
        if (string.IsNullOrWhiteSpace(tokenNumber))
        {
            return NotFound();
        }

        var token = await _tokenManagementService
            .GetTokenByNumberAsync(tokenNumber);

        if (token == null)
        {
            return NotFound();
        }

        var response = new TokenManagementResponse
        {
            Id = token.Id,
            TokenNumber = token.TokenNumber,
            OriginStationId = token.OriginStationId,
            OriginStationName = token.OriginStationName,
            DestinationStationId = token.DestinationStationId,
            DestinationStationName = token.DestinationStationName,
            DistanceKm = token.DistanceKm,
            FareAmount = token.FareAmount,
            FareProduct = token.FareProduct,
            FarePolicyId = token.FarePolicyId,
            PolicyName = token.PolicyName,
            FareSlabId = token.FareSlabId,
            JourneyDate = token.JourneyDate,
            IssuedAt = token.IssuedAt,
            PaymentMethod = token.PaymentMethod,
            Status = token.Status,
            UsedAt = token.UsedAt
        };

        return Ok(response);
    }
}
