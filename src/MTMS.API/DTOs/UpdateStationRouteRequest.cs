
using System.ComponentModel.DataAnnotations;

namespace MTMS.API.DTOs;

public class UpdateStationRouteRequest
{
    [Range(1, int.MaxValue)]
    public int FromStationId { get; set; }

    [Range(1, int.MaxValue)]
    public int ToStationId { get; set; }

    [Range(typeof(decimal), "0.01", "1000")]
    public decimal DistanceKm { get; set; }

    public bool IsActive { get; set; } = true;
}
