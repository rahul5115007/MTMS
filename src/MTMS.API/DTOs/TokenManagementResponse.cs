
namespace MTMS.API.DTOs;

public class TokenManagementResponse
{
    public int Id { get; set; }

    public string TokenNumber { get; set; } = string.Empty;

    public int OriginStationId { get; set; }

    public string OriginStationName { get; set; } = string.Empty;

    public int DestinationStationId { get; set; }

    public string DestinationStationName { get; set; } = string.Empty;

    public decimal DistanceKm { get; set; }

    public decimal FareAmount { get; set; }

    public string FareProduct { get; set; } = string.Empty;

    public int FarePolicyId { get; set; }

    public string PolicyName { get; set; } = string.Empty;

    public int FareSlabId { get; set; }

    public DateTime JourneyDate { get; set; }

    public DateTime IssuedAt { get; set; }

    public string PaymentMethod { get; set; } = string.Empty;

    public string Status { get; set; } = string.Empty;

    public DateTime? UsedAt { get; set; }
}
