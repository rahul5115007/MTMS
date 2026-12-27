
using System.ComponentModel.DataAnnotations;

namespace MTMS.API.DTOs;

public class UpdateFareSlabRequest
{
    [Range(typeof(decimal), "0", "1000")]
    public decimal MinimumDistanceKm { get; set; }

    [Range(typeof(decimal), "0", "1000")]
    public decimal? MaximumDistanceKm { get; set; }

    [Range(typeof(decimal), "0", "10000")]
    public decimal WeekdayFare { get; set; }

    [Range(typeof(decimal), "0", "10000")]
    public decimal SundayHolidayFare { get; set; }
}
