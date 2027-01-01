
using MTMS.Domain.Entities;

namespace MTMS.Application.Interfaces;

public interface IHolidayCalendarService
{
    Task<List<HolidayCalendar>> GetAllHolidaysAsync(
        CancellationToken cancellationToken = default);

    Task<HolidayCalendar?> GetHolidayByIdAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task AddHolidayAsync(
        HolidayCalendar holiday,
        CancellationToken cancellationToken = default);

    Task UpdateHolidayAsync(
        HolidayCalendar holiday,
        CancellationToken cancellationToken = default);

    Task DeactivateHolidayAsync(
        int id,
        CancellationToken cancellationToken = default);
}
