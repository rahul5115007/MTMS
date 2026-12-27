namespace MTMS.API.DTOs.FareCalculation;

public class FareCalculationResponse
{
    public int OriginStationId { get; set; }

    public int DestinationStationId { get; set; }

    public decimal TotalDistanceKm { get; set; }

    public decimal FareAmount { get; set; }

    public string FareProduct { get; set; } = string.Empty;

    public string PolicyName { get; set; } = string.Empty;

    public string FareCategory { get; set; } = string.Empty;

    public int FarePolicyId { get; set; }

    public int FareSlabId { get; set; }

    public List<string> StationNames { get; set; } = new();
}