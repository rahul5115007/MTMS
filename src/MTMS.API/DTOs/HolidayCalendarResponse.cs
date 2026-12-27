
namespace MTMS.API.DTOs;

public class HolidayCalendarResponse
{
    public int Id { get; set; }

    public string HolidayName { get; set; } = string.Empty;

    public DateTime HolidayDate { get; set; }

    public string HolidayType { get; set; } = string.Empty;

    public bool IsActive { get; set; }
}
