
using Microsoft.EntityFrameworkCore;
using MTMS.Application.Interfaces;
using MTMS.Domain.Models;
using MTMS.Infrastructure.Data;

namespace MTMS.Infrastructure.Services;

public class FareCalculationService : IFareCalculationService
{
    private readonly MTMSDbContext _context;
    private readonly IRouteCalculationService _routeCalculationService;

    public FareCalculationService(
        MTMSDbContext context,
        IRouteCalculationService routeCalculationService)
    {
        _context = context;
        _routeCalculationService = routeCalculationService;
    }

    public async Task<FareCalculationResult?> CalculateFareAsync(
        int originStationId,
        int destinationStationId,
        DateTime journeyDate,
        string fareProduct = "Standard")
    {
        // Step 1: Calculate shortest route.
        var route = await _routeCalculationService
            .CalculateShortestRouteAsync(
                originStationId,
                destinationStationId);

        if (route == null)
            return null;

        // Step 2: Find applicable active fare policy.
        var policy = await _context.FarePolicies
            .Include(p => p.FareSlabs)
            .Where(p =>
                p.IsActive &&
                p.FareProduct == fareProduct &&
                p.EffectiveFrom.Date <= journeyDate.Date &&
                (p.EffectiveTo == null ||
                 p.EffectiveTo.Value.Date >= journeyDate.Date))
            .OrderByDescending(p => p.EffectiveFrom)
            .FirstOrDefaultAsync();

        if (policy == null)
            return null;

        // Step 3: Validate complete fare slab structure.
        var slabs = policy.FareSlabs
            .OrderBy(s => s.MinimumDistanceKm)
            .ToList();

        if (!AreSlabsComplete(slabs))
            return null;

        // Step 4: Check Sunday or national holiday.
        bool isSundayOrHoliday =
            journeyDate.DayOfWeek == DayOfWeek.Sunday;

        if (!isSundayOrHoliday)
        {
            isSundayOrHoliday = await _context.HolidayCalendars
                .AnyAsync(h =>
                    h.IsActive &&
                    h.HolidayDate.Date == journeyDate.Date &&
                    h.HolidayType == "National");
        }

        // Step 5: Find matching distance slab.
        var slab = slabs.FirstOrDefault(s =>
            (s.MinimumDistanceKm == 0
                ? route.TotalDistanceKm >= s.MinimumDistanceKm
                : route.TotalDistanceKm > s.MinimumDistanceKm) &&
            (s.MaximumDistanceKm == null ||
             route.TotalDistanceKm <= s.MaximumDistanceKm));

        if (slab == null)
            return null;

        // Step 6: Select applicable fare.
        decimal fare = isSundayOrHoliday
            ? slab.SundayHolidayFare
            : slab.WeekdayFare;

        // Step 7: Return fare calculation result.
        return new FareCalculationResult
        {
            OriginStationId = originStationId,
            DestinationStationId = destinationStationId,
            TotalDistanceKm = route.TotalDistanceKm,
            FareAmount = fare,
            FareProduct = policy.FareProduct,
            PolicyName = policy.PolicyName,
            FareCategory = isSundayOrHoliday
                ? "Sunday/Holiday"
                : "Weekday",
            FarePolicyId = policy.Id,
            FareSlabId = slab.Id,
            StationNames = route.StationNames
        };
    }

    private static bool AreSlabsComplete(
        List<MTMS.Domain.Entities.FareSlab> slabs)
    {
        if (slabs.Count == 0)
            return false;

        // First slab must start at zero.
        if (slabs[0].MinimumDistanceKm != 0)
            return false;

        for (int i = 0; i < slabs.Count; i++)
        {
            var current = slabs[i];

            // Every slab must have a valid range.
            if (current.MaximumDistanceKm.HasValue &&
                current.MaximumDistanceKm.Value <=
                current.MinimumDistanceKm)
            {
                return false;
            }

            // Only the final slab can have no maximum.
            if (i < slabs.Count - 1)
            {
                if (!current.MaximumDistanceKm.HasValue)
                    return false;

                var next = slabs[i + 1];

                // Next slab must start exactly where
                // the previous slab ended.
                if (next.MinimumDistanceKm !=
                    current.MaximumDistanceKm.Value)
                {
                    return false;
                }
            }
            else
            {
                // Final slab must be open-ended.
                if (current.MaximumDistanceKm.HasValue)
                    return false;
            }
        }

        return true;
    }
}
