namespace MTMS.Domain.Models;

public class RouteResult
{
    public int OriginStationId { get; set; }

    public int DestinationStationId { get; set; }

    public decimal TotalDistanceKm { get; set; }

    public List<int> StationIds { get; set; } = new();

    public List<string> StationNames { get; set; } = new();
}