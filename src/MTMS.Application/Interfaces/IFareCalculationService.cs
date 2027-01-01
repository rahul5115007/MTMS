
using MTMS.Domain.Models;

namespace MTMS.Application.Interfaces;

public interface IFareCalculationService
{
    Task<FareCalculationResult?> CalculateFareAsync(
        int originStationId,
        int destinationStationId,
        DateTime journeyDate,
        string fareProduct = "Standard",
        CancellationToken cancellationToken = default);
}
