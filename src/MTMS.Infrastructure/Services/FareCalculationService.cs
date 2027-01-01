
using Microsoft.EntityFrameworkCore;
using MTMS.Application.Interfaces;
using MTMS.Domain.Models;
using MTMS.Infrastructure.Data;

namespace MTMS.Infrastructure.Services;

public class FareCalculationService : IFareCalculationService
{
    private const decimal MaximumDistanceKm = 1000m;
    private const decimal MaximumFare = 10000m;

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
        string fareProduct = "Standard",
        CancellationToken cancellationToken = default)
    {
        // Step 1: Validate input.
        if (originStationId <= 0 ||
            destinationStationId <= 0 ||
            originStationId == destinationStationId)
        {
            return null;
        }

        if (journeyDate == DateTime.MinValue ||
            journeyDate == DateTime.MaxValue)
        {
            return null;
        }

        if (string.IsNullOrWhiteSpace(fareProduct))
        {
            return null;
        }

        fareProduct = fareProduct.Trim();

        if (fareProduct.Equals(
                "Standard",
                StringComparison.OrdinalIgnoreCase))
        {
            fareProduct = "Standard";
        }
        else if (fareProduct.Equals(
                     "Airport Express",
                     StringComparison.OrdinalIgnoreCase))
        {
            fareProduct = "Airport Express";
        }
        else
        {
            return null;
        }

        DateTime date = journeyDate.Date;

        // Step 2: Calculate shortest route.
        var route = await _routeCalculationService
            .CalculateShortestRouteAsync(
                originStationId,
                destinationStationId,
                cancellationToken);

        if (route == null)
        {
            return null;
        }

        // Step 3: Find the applicable active fare policy.
        var policy = await _context.FarePolicies
            .AsNoTracking()
            .Include(p => p.FareSlabs)
            .Where(p =>
                p.IsActive &&
                p.FareProduct == fareProduct &&
                p.EffectiveFrom.Date <= date &&
                (p.EffectiveTo == null ||
                 p.EffectiveTo.Value.Date >= date))
            .OrderByDescending(p => p.EffectiveFrom)
            .ThenByDescending(p => p.Id)
            .FirstOrDefaultAsync(cancellationToken);

        if (policy == null)
        {
            return null;
        }

        // Step 4: Validate the complete fare slab structure.
        var slabs = policy.FareSlabs
            .OrderBy(s => s.MinimumDistanceKm)
            .ThenBy(s => s.Id)
            .ToList();

        if (!AreSlabsComplete(slabs))
        {
            return null;
        }

        // Step 5: Check Sunday or national holiday.
        bool isSundayOrHoliday =
            date.DayOfWeek == DayOfWeek.Sunday;

        if (!isSundayOrHoliday)
        {
            isSundayOrHoliday = await _context.HolidayCalendars
                .AsNoTracking()
                .AnyAsync(h =>
                    h.IsActive &&
                    h.HolidayDate.Date == date &&
                    h.HolidayType == "National",
                    cancellationToken);
        }

        // Step 6: Find matching distance slab.
        // Minimum is inclusive; maximum is exclusive.
        var slab = slabs.FirstOrDefault(s =>
            route.TotalDistanceKm >= s.MinimumDistanceKm &&
            (s.MaximumDistanceKm == null ||
             route.TotalDistanceKm < s.MaximumDistanceKm.Value));

        if (slab == null)
        {
            return null;
        }

        // Step 7: Select applicable fare.
        decimal fare = isSundayOrHoliday
            ? slab.SundayHolidayFare
            : slab.WeekdayFare;

        // Step 8: Return calculation result.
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
        {
            return false;
        }

        // First slab must start at zero.
        if (slabs[0].MinimumDistanceKm != 0)
        {
            return false;
        }

        for (int i = 0; i < slabs.Count; i++)
        {
            var current = slabs[i];

            if (current.MinimumDistanceKm < 0 ||
                current.MinimumDistanceKm > MaximumDistanceKm)
            {
                return false;
            }

            if (current.MaximumDistanceKm.HasValue)
            {
                if (current.MaximumDistanceKm.Value <=
                        current.MinimumDistanceKm ||
                    current.MaximumDistanceKm.Value > MaximumDistanceKm)
                {
                    return false;
                }
            }

            if (current.WeekdayFare < 0 ||
                current.WeekdayFare > MaximumFare ||
                current.SundayHolidayFare < 0 ||
                current.SundayHolidayFare > MaximumFare)
            {
                return false;
            }

            // Only the final slab can be open-ended.
            if (i < slabs.Count - 1)
            {
                if (!current.MaximumDistanceKm.HasValue)
                {
                    return false;
                }

                var next = slabs[i + 1];

                // Adjacent slabs must have no gaps or overlaps.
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
                {
                    return false;
                }
            }
        }

        return true;
    }
}
