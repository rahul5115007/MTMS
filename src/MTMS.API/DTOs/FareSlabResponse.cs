
namespace MTMS.API.DTOs;

public class FareSlabResponse
{
    public int Id { get; set; }

    public int FarePolicyId { get; set; }

    public decimal MinimumDistanceKm { get; set; }

    public decimal? MaximumDistanceKm { get; set; }

    public decimal WeekdayFare { get; set; }

    public decimal SundayHolidayFare { get; set; }
}
