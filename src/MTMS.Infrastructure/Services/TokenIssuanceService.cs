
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
        string fareProduct = "Standard",
        CancellationToken cancellationToken = default)
    {
        // Step 1: Validate journey date.
        if (journeyDate == DateTime.MinValue ||
            journeyDate == DateTime.MaxValue ||
            journeyDate.Date != DateTime.Today)
        {
            return null;
        }

        // Step 2: Validate station IDs.
        if (originStationId <= 0 ||
            destinationStationId <= 0 ||
            originStationId == destinationStationId)
        {
            return null;
        }

        // Step 3: Normalize and validate fare product.
        if (string.IsNullOrWhiteSpace(fareProduct))
        {
            return null;
        }

        fareProduct = fareProduct.Trim();

        if (fareProduct.Equals(
                "Standard",
                StringComparison.OrdinalIgnoreCase))
        {
            fareProduct = "Standard";
        }
        else if (fareProduct.Equals(
                     "Airport Express",
                     StringComparison.OrdinalIgnoreCase))
        {
            fareProduct = "Airport Express";
        }
        else
        {
            return null;
        }

        cancellationToken.ThrowIfCancellationRequested();

        // Step 4: Calculate applicable fare.
        var fareResult = await _fareCalculationService.CalculateFareAsync(
            originStationId,
            destinationStationId,
            journeyDate,
            fareProduct,
            cancellationToken);

        if (fareResult == null)
        {
            return null;
        }

        // Step 5: Validate fare calculation result.
        if (fareResult.OriginStationId != originStationId ||
            fareResult.DestinationStationId != destinationStationId ||
            fareResult.TotalDistanceKm <= 0 ||
            fareResult.FareAmount < 0 ||
            fareResult.FarePolicyId <= 0 ||
            fareResult.FareSlabId <= 0 ||
            string.IsNullOrWhiteSpace(fareResult.FareProduct) ||
            string.IsNullOrWhiteSpace(fareResult.PolicyName) ||
            fareResult.StationNames == null ||
            fareResult.StationNames.Count < 2 ||
            fareResult.StationNames.Any(string.IsNullOrWhiteSpace))
        {
            return null;
        }

        // Step 6: Generate unique token number.
        var issuedAtUtc = DateTime.UtcNow;

        var tokenNumber =
            $"MTM-{issuedAtUtc:yyyyMMdd}-{Guid.NewGuid():N}";

        // Step 7: Create token transaction.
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
            IssuedAt = issuedAtUtc,

            PaymentMethod = "Cash",
            Status = "Issued"
        };

        // Step 8: Save token transaction.
        _context.TokenTransactions.Add(transaction);

        await _context.SaveChangesAsync(cancellationToken);

        return transaction;
    }
}
