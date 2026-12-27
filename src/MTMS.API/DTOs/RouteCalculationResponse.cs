
namespace MTMS.API.DTOs;

public class RouteCalculationResponse
{
    public int OriginStationId { get; set; }

    public int DestinationStationId { get; set; }

    public decimal TotalDistanceKm { get; set; }

    public List<int> StationIds { get; set; } = [];

    public List<string> StationNames { get; set; } = [];
}
