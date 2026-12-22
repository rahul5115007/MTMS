using Microsoft.EntityFrameworkCore;
using MTMS.Application.Interfaces;
using MTMS.Domain.Entities;
using MTMS.Infrastructure.Data;

namespace MTMS.Infrastructure.Services;

public class HolidayCalendarService : IHolidayCalendarService
{
    private readonly MTMSDbContext _context;

    public HolidayCalendarService(MTMSDbContext context)
    {
        _context = context;
    }

    public async Task<List<HolidayCalendar>> GetAllHolidaysAsync()
    {
        return await _context.HolidayCalendars
            .AsNoTracking()
            .OrderBy(h => h.HolidayDate)
            .ToListAsync();
    }

    public async Task<HolidayCalendar?> GetHolidayByIdAsync(int id)
    {
        return await _context.HolidayCalendars
            .FirstOrDefaultAsync(h => h.Id == id);
    }

    public async Task AddHolidayAsync(HolidayCalendar holiday)
    {
        holiday.HolidayName = holiday.HolidayName.Trim();
        holiday.HolidayType = holiday.HolidayType.Trim();

        bool exists = await _context.HolidayCalendars
            .AnyAsync(h => h.HolidayDate.Date == holiday.HolidayDate.Date);

        if (exists)
            throw new InvalidOperationException(
                "A holiday is already registered for this date.");

        _context.HolidayCalendars.Add(holiday);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateHolidayAsync(HolidayCalendar holiday)
    {
        var existing = await _context.HolidayCalendars
            .FirstOrDefaultAsync(h => h.Id == holiday.Id);

        if (existing == null)
            throw new KeyNotFoundException("Holiday not found.");

        bool duplicate = await _context.HolidayCalendars
            .AnyAsync(h => h.Id != holiday.Id &&
                           h.HolidayDate.Date == holiday.HolidayDate.Date);

        if (duplicate)
            throw new InvalidOperationException(
                "A holiday is already registered for this date.");

        existing.HolidayName = holiday.HolidayName.Trim();
        existing.HolidayDate = holiday.HolidayDate;
        existing.HolidayType = holiday.HolidayType.Trim();
        existing.IsActive = holiday.IsActive;

        await _context.SaveChangesAsync();
    }

    public async Task DeactivateHolidayAsync(int id)
    {
        var holiday = await _context.HolidayCalendars.FindAsync(id);

        if (holiday == null)
            throw new KeyNotFoundException("Holiday not found.");

        holiday.IsActive = false;

        await _context.SaveChangesAsync();
    }
}