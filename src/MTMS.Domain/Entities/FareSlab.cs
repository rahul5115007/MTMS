
using System.ComponentModel.DataAnnotations;

namespace MTMS.Domain.Entities;

public class FareSlab
{
    public int Id { get; set; }

    public int FarePolicyId { get; set; }

    public FarePolicy FarePolicy { get; set; } = null!;

    [Range(0, 1000)]
    public decimal MinimumDistanceKm { get; set; }

    [Range(0, 1000)]
    public decimal? MaximumDistanceKm { get; set; }

    [Range(0, 10000)]
    public decimal WeekdayFare { get; set; }

    [Range(0, 10000)]
    public decimal SundayHolidayFare { get; set; }
}
