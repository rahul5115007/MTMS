
namespace MTMS.API.DTOs;

public class StationRouteResponse
{
    public int Id { get; set; }

    public int FromStationId { get; set; }

    public string FromStationCode { get; set; } = string.Empty;

    public string FromStationName { get; set; } = string.Empty;

    public int ToStationId { get; set; }

    public string ToStationCode { get; set; } = string.Empty;

    public string ToStationName { get; set; } = string.Empty;

    public decimal DistanceKm { get; set; }

    public bool IsActive { get; set; }
}
