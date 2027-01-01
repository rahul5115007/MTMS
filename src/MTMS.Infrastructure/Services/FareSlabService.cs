
using Microsoft.EntityFrameworkCore;
using MTMS.Application.Interfaces;
using MTMS.Domain.Entities;
using MTMS.Infrastructure.Data;

namespace MTMS.Infrastructure.Services;

public class FareSlabService : IFareSlabService
{
    private const int MaximumResults = 100;
    private const decimal MaximumDistance = 1000m;
    private const decimal MaximumFare = 10000m;

    private readonly MTMSDbContext _context;

    public FareSlabService(MTMSDbContext context)
    {
        _context = context;
    }

    public async Task<List<FareSlab>> GetSlabsByPolicyAsync(
        int farePolicyId,
        CancellationToken cancellationToken = default)
    {
        if (farePolicyId <= 0)
        {
            return new List<FareSlab>();
        }

        return await _context.FareSlabs
            .Where(s => s.FarePolicyId == farePolicyId)
            .AsNoTracking()
            .OrderBy(s => s.MinimumDistanceKm)
            .ThenBy(s => s.Id)
            .Take(MaximumResults)
            .ToListAsync(cancellationToken);
    }

    public async Task<FareSlab?> GetSlabByIdAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        if (id <= 0)
        {
            return null;
        }

        return await _context.FareSlabs
            .AsNoTracking()
            .FirstOrDefaultAsync(
                s => s.Id == id,
                cancellationToken);
    }

    public async Task AddSlabAsync(
        FareSlab slab,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(slab);

        await ValidateSlabAsync(
            slab,
            cancellationToken: cancellationToken);

        _context.FareSlabs.Add(slab);

        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateSlabAsync(
        FareSlab slab,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(slab);

        if (slab.Id <= 0)
        {
            throw new ArgumentException(
                "A valid fare slab ID is required.",
                nameof(slab));
        }

        var existingSlab = await _context.FareSlabs
            .FirstOrDefaultAsync(
                s => s.Id == slab.Id,
                cancellationToken);

        if (existingSlab == null)
        {
            throw new KeyNotFoundException(
                "Fare slab not found.");
        }

        // A slab cannot be moved to another fare policy through this update.
        slab.FarePolicyId = existingSlab.FarePolicyId;

        await ValidateSlabAsync(
            slab,
            slab.Id,
            cancellationToken);

        existingSlab.MinimumDistanceKm = slab.MinimumDistanceKm;
        existingSlab.MaximumDistanceKm = slab.MaximumDistanceKm;
        existingSlab.WeekdayFare = slab.WeekdayFare;
        existingSlab.SundayHolidayFare = slab.SundayHolidayFare;

        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteSlabAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        if (id <= 0)
        {
            throw new ArgumentException(
                "A valid fare slab ID is required.",
                nameof(id));
        }

        var slab = await _context.FareSlabs
            .FirstOrDefaultAsync(
                s => s.Id == id,
                cancellationToken);

        if (slab == null)
        {
            throw new KeyNotFoundException(
                "Fare slab not found.");
        }

        _context.FareSlabs.Remove(slab);

        await _context.SaveChangesAsync(cancellationToken);
    }

    private async Task ValidateSlabAsync(
        FareSlab slab,
        int? excludedSlabId = null,
        CancellationToken cancellationToken = default)
    {
        if (slab.FarePolicyId <= 0)
        {
            throw new ArgumentException(
                "A valid fare policy must be selected.");
        }

        if (slab.MinimumDistanceKm < 0 ||
            slab.MinimumDistanceKm > MaximumDistance)
        {
            throw new ArgumentException(
                "Minimum distance must be between 0 and 1000 km.");
        }

        if (slab.MaximumDistanceKm.HasValue &&
            (slab.MaximumDistanceKm.Value <= slab.MinimumDistanceKm ||
             slab.MaximumDistanceKm.Value > MaximumDistance))
        {
            throw new ArgumentException(
                "Maximum distance must be greater than minimum distance and cannot exceed 1000 km.");
        }

        if (slab.WeekdayFare < 0 ||
            slab.WeekdayFare > MaximumFare ||
            slab.SundayHolidayFare < 0 ||
            slab.SundayHolidayFare > MaximumFare)
        {
            throw new ArgumentException(
                "Fare amounts must be between 0 and 10000.");
        }

        var policyExists = await _context.FarePolicies
            .AnyAsync(
                p => p.Id == slab.FarePolicyId,
                cancellationToken);

        if (!policyExists)
        {
            throw new KeyNotFoundException(
                "Selected fare policy does not exist.");
        }

        var newEnd = slab.MaximumDistanceKm;

        var overlappingSlabExists =
            await _context.FareSlabs.AnyAsync(
                existing =>
                    existing.FarePolicyId == slab.FarePolicyId &&
                    (!excludedSlabId.HasValue ||
                     existing.Id != excludedSlabId.Value) &&

                    // Existing range ends after the new range starts.
                    (existing.MaximumDistanceKm == null ||
                     existing.MaximumDistanceKm > slab.MinimumDistanceKm) &&

                    // New range ends after the existing range starts.
                    (newEnd == null ||
                     existing.MinimumDistanceKm < newEnd.Value),

                cancellationToken);

        if (overlappingSlabExists)
        {
            throw new InvalidOperationException(
                "This distance range overlaps an existing fare slab.");
        }
    }
}
