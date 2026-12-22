
using Microsoft.EntityFrameworkCore;
using MTMS.Application.Interfaces;
using MTMS.Domain.Entities;
using MTMS.Infrastructure.Data;

namespace MTMS.Infrastructure.Services;

public class FareSlabService : IFareSlabService
{
    private readonly MTMSDbContext _context;

    public FareSlabService(MTMSDbContext context)
    {
        _context = context;
    }

    public async Task<List<FareSlab>> GetSlabsByPolicyAsync(
        int farePolicyId)
    {
        return await _context.FareSlabs
            .Where(s => s.FarePolicyId == farePolicyId)
            .AsNoTracking()
            .OrderBy(s => s.MinimumDistanceKm)
            .ToListAsync();
    }

    public async Task<FareSlab?> GetSlabByIdAsync(int id)
    {
        return await _context.FareSlabs
            .FirstOrDefaultAsync(s => s.Id == id);
    }

    public async Task AddSlabAsync(FareSlab slab)
    {
        await ValidateSlabAsync(slab);

        _context.FareSlabs.Add(slab);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateSlabAsync(FareSlab slab)
    {
        var existingSlab = await _context.FareSlabs
            .FirstOrDefaultAsync(s => s.Id == slab.Id);

        if (existingSlab == null)
            throw new KeyNotFoundException("Fare slab not found.");

        await ValidateSlabAsync(slab, slab.Id);

        existingSlab.MinimumDistanceKm = slab.MinimumDistanceKm;
        existingSlab.MaximumDistanceKm = slab.MaximumDistanceKm;
        existingSlab.WeekdayFare = slab.WeekdayFare;
        existingSlab.SundayHolidayFare = slab.SundayHolidayFare;

        await _context.SaveChangesAsync();
    }

    public async Task DeleteSlabAsync(int id)
    {
        var slab = await _context.FareSlabs
            .FirstOrDefaultAsync(s => s.Id == id);

        if (slab == null)
            throw new KeyNotFoundException("Fare slab not found.");

        _context.FareSlabs.Remove(slab);
        await _context.SaveChangesAsync();
    }

    private async Task ValidateSlabAsync(
        FareSlab slab,
        int? excludedSlabId = null)
    {
        if (slab.FarePolicyId <= 0)
        {
            throw new InvalidOperationException(
                "A valid fare policy must be selected.");
        }

        if (slab.MinimumDistanceKm < 0 ||
            slab.MinimumDistanceKm > 1000)
        {
            throw new InvalidOperationException(
                "Minimum distance must be between 0 and 1000 km.");
        }

        if (slab.MaximumDistanceKm.HasValue &&
            (slab.MaximumDistanceKm.Value <= slab.MinimumDistanceKm ||
             slab.MaximumDistanceKm.Value > 1000))
        {
            throw new InvalidOperationException(
                "Maximum distance must be greater than minimum distance and cannot exceed 1000 km.");
        }

        if (slab.WeekdayFare < 0 ||
            slab.WeekdayFare > 10000 ||
            slab.SundayHolidayFare < 0 ||
            slab.SundayHolidayFare > 10000)
        {
            throw new InvalidOperationException(
                "Fare amounts must be between 0 and 10000.");
        }

        var policyExists = await _context.FarePolicies
            .AnyAsync(p => p.Id == slab.FarePolicyId);

        if (!policyExists)
        {
            throw new InvalidOperationException(
                "Selected fare policy does not exist.");
        }

        var existingSlabs = await _context.FareSlabs
            .Where(s =>
                s.FarePolicyId == slab.FarePolicyId &&
                s.Id != excludedSlabId)
            .ToListAsync();

        foreach (var existing in existingSlabs)
        {
            var newEnd = slab.MaximumDistanceKm
                ?? decimal.MaxValue;

            var existingEnd = existing.MaximumDistanceKm
                ?? decimal.MaxValue;

            bool overlaps =
                slab.MinimumDistanceKm < existingEnd &&
                existing.MinimumDistanceKm < newEnd;

            if (overlaps)
            {
                throw new InvalidOperationException(
                    "This distance range overlaps an existing fare slab.");
            }
        }
    }
}
