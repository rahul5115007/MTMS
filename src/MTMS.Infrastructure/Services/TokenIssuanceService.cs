
using MTMS.Application.Interfaces;
using MTMS.Domain.Entities;
using MTMS.Infrastructure.Data;

namespace MTMS.Infrastructure.Services;

public class TokenIssuanceService : ITokenIssuanceService
{
    private readonly MTMSDbContext _context;
    private readonly IFareCalculationService _fareCalculationService;

    public TokenIssuanceService(
        MTMSDbContext context,
        IFareCalculationService fareCalculationService)
    {
        _context = context;
        _fareCalculationService = fareCalculationService;
    }

    public async Task<TokenTransaction?> IssueTokenAsync(
        int originStationId,
        int destinationStationId,
        DateTime journeyDate,
        string fareProduct = "Standard")
    {
        // Step 1: Validate journey date.
        // Release 1 tokens are valid only on the date of issue.
        if (journeyDate.Date != DateTime.Today)
        {
            return null;
        }

        // Step 2: Validate origin and destination.
        if (originStationId <= 0 ||
            destinationStationId <= 0 ||
            originStationId == destinationStationId)
        {
            return null;
        }

        // Step 3: Validate fare product.
        if (fareProduct != "Standard" &&
            fareProduct != "Airport Express")
        {
            return null;
        }

        // Step 4: Calculate applicable fare.
        var fareResult = await _fareCalculationService.CalculateFareAsync(
            originStationId,
            destinationStationId,
            journeyDate,
            fareProduct);

        if (fareResult == null)
        {
            return null;
        }

        // Step 5: Generate unique token number.
        var tokenNumber =
            $"MTM-{DateTime.Now:yyyyMMdd}-{Guid.NewGuid():N}";

        // Step 6: Create token transaction.
        var transaction = new TokenTransaction
        {
            TokenNumber = tokenNumber,

            OriginStationId = fareResult.OriginStationId,
            OriginStationName = fareResult.StationNames.First(),

            DestinationStationId = fareResult.DestinationStationId,
            DestinationStationName = fareResult.StationNames.Last(),

            DistanceKm = fareResult.TotalDistanceKm,
            FareAmount = fareResult.FareAmount,

            FareProduct = fareResult.FareProduct,
            FarePolicyId = fareResult.FarePolicyId,
            PolicyName = fareResult.PolicyName,
            FareSlabId = fareResult.FareSlabId,

            JourneyDate = journeyDate.Date,
            IssuedAt = DateTime.Now,

            PaymentMethod = "Cash",
            Status = "Issued"
        };

        // Step 7: Save token in SQL Server.
        _context.TokenTransactions.Add(transaction);

        await _context.SaveChangesAsync();

        return transaction;
    }
}
