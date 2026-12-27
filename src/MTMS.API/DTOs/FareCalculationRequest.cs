using System.ComponentModel.DataAnnotations;

namespace MTMS.API.DTOs.FareCalculation;

public class FareCalculationRequest
{
    [Range(1, int.MaxValue)]
    public int OriginStationId { get; set; }

    [Range(1, int.MaxValue)]
    public int DestinationStationId { get; set; }

    public DateTime JourneyDate { get; set; }

    [Required]
    [StringLength(50)]
    public string FareProduct { get; set; } = "Standard";
}