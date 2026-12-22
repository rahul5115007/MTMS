
using System.ComponentModel.DataAnnotations;

namespace MTMS.Domain.Entities;

public class TokenTransaction
{
    public int Id { get; set; }

    [Required]
    [StringLength(50)]
    public string TokenNumber { get; set; } = string.Empty;

    public int OriginStationId { get; set; }

    [Required]
    [StringLength(100)]
    public string OriginStationName { get; set; } = string.Empty;

    public int DestinationStationId { get; set; }

    [Required]
    [StringLength(100)]
    public string DestinationStationName { get; set; } = string.Empty;

    public decimal DistanceKm { get; set; }

    public decimal FareAmount { get; set; }

    [Required]
    [StringLength(30)]
    public string FareProduct { get; set; } = "Standard";

    public int FarePolicyId { get; set; }

    [Required]
    [StringLength(100)]
    public string PolicyName { get; set; } = string.Empty;

    public int FareSlabId { get; set; }

    public DateTime JourneyDate { get; set; }

    public DateTime IssuedAt { get; set; } = DateTime.Now;

    [Required]
    [StringLength(20)]
    public string PaymentMethod { get; set; } = "Cash";

    [Required]
    [StringLength(20)]
    public string Status { get; set; } = "Issued";

    public DateTime? UsedAt { get; set; }
}
