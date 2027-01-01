
using Microsoft.EntityFrameworkCore;
using MTMS.Application.Interfaces;
using MTMS.Domain.Entities;
using MTMS.Infrastructure.Data;

namespace MTMS.Infrastructure.Services;

public class HolidayCalendarService : IHolidayCalendarService
{
    private const int MaximumResults = 500;

    private readonly MTMSDbContext _context;

    public HolidayCalendarService(MTMSDbContext context)
    {
        _context = context;
    }

    public async Task<List<HolidayCalendar>> GetAllHolidaysAsync(
        CancellationToken cancellationToken = default)
    {
        return await _context.HolidayCalendars
            .AsNoTracking()
            .OrderBy(h => h.HolidayDate)
            .ThenBy(h => h.Id)
            .Take(MaximumResults)
            .ToListAsync(cancellationToken);
    }

    public async Task<HolidayCalendar?> GetHolidayByIdAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        if (id <= 0)
        {
            return null;
        }

        return await _context.HolidayCalendars
            .AsNoTracking()
            .FirstOrDefaultAsync(
                h => h.Id == id,
                cancellationToken);
    }

    public async Task AddHolidayAsync(
        HolidayCalendar holiday,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(holiday);

        await ValidateHolidayAsync(
            holiday,
            excludedHolidayId: null,
            cancellationToken);

        _context.HolidayCalendars.Add(holiday);

        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateHolidayAsync(
        HolidayCalendar holiday,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(holiday);

        if (holiday.Id <= 0)
        {
            throw new ArgumentException(
                "A valid holiday ID is required.",
                nameof(holiday));
        }

        var existing = await _context.HolidayCalendars
            .FirstOrDefaultAsync(
                h => h.Id == holiday.Id,
                cancellationToken);

        if (existing == null)
        {
            throw new KeyNotFoundException("Holiday not found.");
        }

        await ValidateHolidayAsync(
            holiday,
            holiday.Id,
            cancellationToken);

        existing.HolidayName = holiday.HolidayName;
        existing.HolidayDate = holiday.HolidayDate.Date;
        existing.HolidayType = holiday.HolidayType;
        existing.IsActive = holiday.IsActive;

        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task DeactivateHolidayAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        if (id <= 0)
        {
            throw new ArgumentException(
                "A valid holiday ID is required.",
                nameof(id));
        }

        var holiday = await _context.HolidayCalendars
            .FirstOrDefaultAsync(
                h => h.Id == id,
                cancellationToken);

        if (holiday == null)
        {
            throw new KeyNotFoundException("Holiday not found.");
        }

        holiday.IsActive = false;

        await _context.SaveChangesAsync(cancellationToken);
    }

    private async Task ValidateHolidayAsync(
        HolidayCalendar holiday,
        int? excludedHolidayId,
        CancellationToken cancellationToken)
    {
        holiday.HolidayName = holiday.HolidayName?.Trim()
            ?? string.Empty;

        holiday.HolidayType = holiday.HolidayType?.Trim()
            ?? string.Empty;

        if (string.IsNullOrWhiteSpace(holiday.HolidayName))
        {
            throw new ArgumentException("Holiday name is required.");
        }

        if (holiday.HolidayName.Length > 100)
        {
            throw new ArgumentException(
                "Holiday name cannot exceed 100 characters.");
        }

        if (string.IsNullOrWhiteSpace(holiday.HolidayType))
        {
            throw new ArgumentException("Holiday type is required.");
        }

        if (holiday.HolidayType.Length > 50)
        {
            throw new ArgumentException(
                "Holiday type cannot exceed 50 characters.");
        }

        if (holiday.HolidayDate == DateTime.MinValue ||
            holiday.HolidayDate == DateTime.MaxValue)
        {
            throw new ArgumentException(
                "A valid holiday date is required.");
        }

        holiday.HolidayDate = holiday.HolidayDate.Date;

        bool duplicate = await _context.HolidayCalendars
            .AnyAsync(
                h => h.Id != excludedHolidayId &&
                     h.HolidayDate == holiday.HolidayDate,
                cancellationToken);

        if (duplicate)
        {
            throw new InvalidOperationException(
                "A holiday is already registered for this date.");
        }
    }
}
