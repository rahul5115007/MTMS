
using System.ComponentModel.DataAnnotations;

namespace MTMS.API.DTOs;

public class CreateStationRouteRequest
{
    [Range(1, int.MaxValue)]
    public int FromStationId { get; set; }

    [Range(1, int.MaxValue)]
    public int ToStationId { get; set; }

    [Range(typeof(decimal), "0.01", "1000")]
    public decimal DistanceKm { get; set; }
}
