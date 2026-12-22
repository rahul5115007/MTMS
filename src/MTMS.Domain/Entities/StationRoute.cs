
using System.ComponentModel.DataAnnotations;

namespace MTMS.Domain.Entities;

public class StationRoute
{
    public int Id { get; set; }

    public int FromStationId { get; set; }

    public Station? FromStation { get; set; }

    public int ToStationId { get; set; }

    public Station? ToStation { get; set; }

    [Range(0.01, 1000)]
    public decimal DistanceKm { get; set; }

    public bool IsActive { get; set; } = true;
}
