
using Microsoft.EntityFrameworkCore;
using MTMS.Infrastructure.Services;
using MTMS.IntegrationTests.Fixtures;

using HolidayCalendarEntity = MTMS.Domain.Entities.HolidayCalendar;

using Xunit;

namespace MTMS.IntegrationTests;

public class HolidayCalendarIntegrationTests
    : IClassFixture<SqlServerFixture>
{
    private readonly SqlServerFixture _fixture;

    public HolidayCalendarIntegrationTests(SqlServerFixture fixture)
    {
        _fixture = fixture;
    }

    // 1. Get all holidays
    [Fact]
    public async Task GetAllHolidaysAsync_ReturnsHolidaysInDateOrder()
    {
        var first = CreateHoliday("First Holiday", 2098, 1, 10);
        var second = CreateHoliday("Second Holiday", 2098, 1, 5);

        try
        {
            _fixture.Context.HolidayCalendars.AddRange(first, second);
            await _fixture.Context.SaveChangesAsync();

            var service = new HolidayCalendarService(_fixture.Context);

            var results = await service.GetAllHolidaysAsync();

            var firstIndex = results.FindIndex(h => h.Id == first.Id);
            var secondIndex = results.FindIndex(h => h.Id == second.Id);

            Assert.True(firstIndex >= 0);
            Assert.True(secondIndex >= 0);
            Assert.True(secondIndex < firstIndex);
        }
        finally
        {
            await CleanupAsync(first.Id, second.Id);
        }
    }

    // 2. Get holiday by ID
    [Fact]
    public async Task GetHolidayByIdAsync_ReturnsCorrectHoliday()
    {
        var holiday = CreateHoliday("Test Holiday", 2098, 2, 10);

        try
        {
            await SaveHolidayAsync(holiday);

            var service = new HolidayCalendarService(_fixture.Context);

            var result = await service.GetHolidayByIdAsync(holiday.Id);

            Assert.NotNull(result);
            Assert.Equal(holiday.Id, result.Id);
            Assert.Equal(holiday.HolidayName, result.HolidayName);
            Assert.Equal(holiday.HolidayDate, result.HolidayDate);
        }
        finally
        {
            await CleanupAsync(holiday.Id);
        }
    }

    // 3. Add a new holiday
    [Fact]
    public async Task AddHolidayAsync_SavesHolidayToSqlServer()
    {
        var holiday = CreateHoliday("Integration Holiday", 2098, 3, 10);

        try
        {
            holiday.HolidayName = " Integration Holiday ";
            holiday.HolidayType = " National ";

            var service = new HolidayCalendarService(_fixture.Context);

            await service.AddHolidayAsync(holiday);

            var savedHoliday = await _fixture.Context.HolidayCalendars
                .AsNoTracking()
                .FirstOrDefaultAsync(h => h.Id == holiday.Id);

            Assert.NotNull(savedHoliday);
            Assert.Equal("Integration Holiday", savedHoliday.HolidayName);
            Assert.Equal("National", savedHoliday.HolidayType);
            Assert.True(savedHoliday.IsActive);
        }
        finally
        {
            await CleanupAsync(holiday.Id);
        }
    }

    // 4. Update an existing holiday
    [Fact]
    public async Task UpdateHolidayAsync_UpdatesHolidayInSqlServer()
    {
        var holiday = CreateHoliday("Original Holiday", 2098, 4, 10);

        try
        {
            await SaveHolidayAsync(holiday);

            var updatedHoliday = new HolidayCalendarEntity
            {
                Id = holiday.Id,
                HolidayName = " Updated Holiday ",
                HolidayDate = new DateTime(2098, 4, 11),
                HolidayType = " National ",
                IsActive = false
            };

            var service = new HolidayCalendarService(_fixture.Context);

            await service.UpdateHolidayAsync(updatedHoliday);

            var savedHoliday = await _fixture.Context.HolidayCalendars
                .AsNoTracking()
                .FirstAsync(h => h.Id == holiday.Id);

            Assert.Equal("Updated Holiday", savedHoliday.HolidayName);
            Assert.Equal(new DateTime(2098, 4, 11), savedHoliday.HolidayDate);
            Assert.Equal("National", savedHoliday.HolidayType);
            Assert.False(savedHoliday.IsActive);
        }
        finally
        {
            await CleanupAsync(holiday.Id);
        }
    }

    // 5. Deactivate a holiday
    [Fact]
    public async Task DeactivateHolidayAsync_SetsHolidayInactive()
    {
        var holiday = CreateHoliday("Deactivate Holiday", 2098, 5, 10);

        try
        {
            await SaveHolidayAsync(holiday);

            var service = new HolidayCalendarService(_fixture.Context);

            await service.DeactivateHolidayAsync(holiday.Id);

            var savedHoliday = await _fixture.Context.HolidayCalendars
                .AsNoTracking()
                .FirstAsync(h => h.Id == holiday.Id);

            Assert.False(savedHoliday.IsActive);
        }
        finally
        {
            await CleanupAsync(holiday.Id);
        }
    }

    // 6. Reject duplicate holiday date
    [Fact]
    public async Task AddHolidayAsync_DuplicateDate_ThrowsException()
    {
        var first = CreateHoliday("First Holiday", 2098, 6, 10);
        var second = CreateHoliday("Second Holiday", 2098, 6, 10);

        try
        {
            await SaveHolidayAsync(first);

            var service = new HolidayCalendarService(_fixture.Context);

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.AddHolidayAsync(second));
        }
        finally
        {
            await CleanupAsync(first.Id, second.Id);
        }
    }

    // 7. Allow holidays on different dates
    [Fact]
    public async Task AddHolidayAsync_DifferentDates_SavesSuccessfully()
    {
        var first = CreateHoliday("First Holiday", 2098, 7, 10);
        var second = CreateHoliday("Second Holiday", 2098, 7, 11);

        try
        {
            var service = new HolidayCalendarService(_fixture.Context);

            await service.AddHolidayAsync(first);
            await service.AddHolidayAsync(second);

            Assert.True(first.Id > 0);
            Assert.True(second.Id > 0);
        }
        finally
        {
            await CleanupAsync(first.Id, second.Id);
        }
    }

    // 8. Reject update with duplicate date
    [Fact]
    public async Task UpdateHolidayAsync_DuplicateDate_ThrowsException()
    {
        var first = CreateHoliday("First Holiday", 2098, 8, 10);
        var second = CreateHoliday("Second Holiday", 2098, 8, 11);

        try
        {
            _fixture.Context.HolidayCalendars.AddRange(first, second);
            await _fixture.Context.SaveChangesAsync();

            var updatedHoliday = new HolidayCalendarEntity
            {
                Id = second.Id,
                HolidayName = "Updated Holiday",
                HolidayDate = first.HolidayDate,
                HolidayType = "National",
                IsActive = true
            };

            var service = new HolidayCalendarService(_fixture.Context);

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.UpdateHolidayAsync(updatedHoliday));
        }
        finally
        {
            await CleanupAsync(first.Id, second.Id);
        }
    }

    // 9. Allow updating a holiday without changing its own date
    [Fact]
    public async Task UpdateHolidayAsync_SameDate_UpdatesSuccessfully()
    {
        var holiday = CreateHoliday("Original Holiday", 2098, 9, 10);

        try
        {
            await SaveHolidayAsync(holiday);

            var updatedHoliday = new HolidayCalendarEntity
            {
                Id = holiday.Id,
                HolidayName = "Updated Holiday",
                HolidayDate = holiday.HolidayDate,
                HolidayType = "Regional",
                IsActive = true
            };

            var service = new HolidayCalendarService(_fixture.Context);

            await service.UpdateHolidayAsync(updatedHoliday);

            var savedHoliday = await _fixture.Context.HolidayCalendars
                .AsNoTracking()
                .FirstAsync(h => h.Id == holiday.Id);

            Assert.Equal("Updated Holiday", savedHoliday.HolidayName);
            Assert.Equal("Regional", savedHoliday.HolidayType);
        }
        finally
        {
            await CleanupAsync(holiday.Id);
        }
    }

    // 10. Reject update when holiday does not exist
    [Fact]
    public async Task UpdateHolidayAsync_MissingHoliday_ThrowsException()
    {
        var service = new HolidayCalendarService(_fixture.Context);

        var holiday = new HolidayCalendarEntity
        {
            Id = int.MaxValue,
            HolidayName = "Missing Holiday",
            HolidayDate = new DateTime(2098, 10, 10),
            HolidayType = "National"
        };

        await Assert.ThrowsAsync<KeyNotFoundException>(
            () => service.UpdateHolidayAsync(holiday));
    }

    // 11. Reject deactivation when holiday does not exist
    [Fact]
    public async Task DeactivateHolidayAsync_MissingHoliday_ThrowsException()
    {
        var service = new HolidayCalendarService(_fixture.Context);

        await Assert.ThrowsAsync<KeyNotFoundException>(
            () => service.DeactivateHolidayAsync(int.MaxValue));
    }

    // 12. Reject duplicate date when existing holiday is inactive
    [Fact]
    public async Task AddHolidayAsync_InactiveHolidaySameDate_ThrowsException()
    {
        var existing = CreateHoliday("Inactive Holiday", 2098, 11, 10);
        existing.IsActive = false;

        var newHoliday = CreateHoliday("New Holiday", 2098, 11, 10);

        try
        {
            await SaveHolidayAsync(existing);

            var service = new HolidayCalendarService(_fixture.Context);

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.AddHolidayAsync(newHoliday));
        }
        finally
        {
            await CleanupAsync(existing.Id, newHoliday.Id);
        }
    }

    // Helpers

    private static HolidayCalendarEntity CreateHoliday(
        string name,
        int year,
        int month,
        int day)
    {
        return new HolidayCalendarEntity
        {
            HolidayName = name,
            HolidayDate = new DateTime(year, month, day),
            HolidayType = "National",
            IsActive = true
        };
    }

    private async Task SaveHolidayAsync(HolidayCalendarEntity holiday)
    {
        _fixture.Context.HolidayCalendars.Add(holiday);
        await _fixture.Context.SaveChangesAsync();
    }

    private async Task CleanupAsync(params int[] holidayIds)
    {
        if (holidayIds.Length == 0)
        {
            return;
        }

        var holidays = await _fixture.Context.HolidayCalendars
            .Where(h => holidayIds.Contains(h.Id))
            .ToListAsync();

        _fixture.Context.HolidayCalendars.RemoveRange(holidays);

        await _fixture.Context.SaveChangesAsync();
    }
}
