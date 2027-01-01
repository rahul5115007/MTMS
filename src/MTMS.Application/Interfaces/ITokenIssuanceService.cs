
using MTMS.Domain.Entities;

namespace MTMS.Application.Interfaces;

public interface ITokenIssuanceService
{
    Task<TokenTransaction?> IssueTokenAsync(
        int originStationId,
        int destinationStationId,
        DateTime journeyDate,
        string fareProduct = "Standard",
        CancellationToken cancellationToken = default);
}
