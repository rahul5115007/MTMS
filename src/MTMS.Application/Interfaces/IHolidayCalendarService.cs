using MTMS.Domain.Entities;

namespace MTMS.Application.Interfaces;

public interface IHolidayCalendarService
{
    Task<List<HolidayCalendar>> GetAllHolidaysAsync();

    Task<HolidayCalendar?> GetHolidayByIdAsync(int id);

    Task AddHolidayAsync(HolidayCalendar holiday);

    Task UpdateHolidayAsync(HolidayCalendar holiday);

    Task DeactivateHolidayAsync(int id);
}