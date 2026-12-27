
using System.ComponentModel.DataAnnotations;

namespace MTMS.API.DTOs;

public class RouteCalculationRequest
{
    [Range(1, int.MaxValue)]
    public int OriginStationId { get; set; }

    [Range(1, int.MaxValue)]
    public int DestinationStationId { get; set; }
}
