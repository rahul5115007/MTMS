
namespace MTMS.API.DTOs;

public class GateValidationResponse
{
    public string TokenNumber { get; set; } = string.Empty;

    public int GateStationId { get; set; }

    public bool IsSuccessful { get; set; }

    public string Message { get; set; } = string.Empty;
}
