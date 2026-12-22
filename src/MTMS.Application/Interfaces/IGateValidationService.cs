
namespace MTMS.Application.Interfaces;

public interface IGateValidationService
{
    Task<bool> ValidateAndUseTokenAsync(
        string tokenNumber,
        int gateStationId);
}
