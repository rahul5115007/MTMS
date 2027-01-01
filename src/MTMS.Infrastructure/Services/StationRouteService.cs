
using Microsoft.EntityFrameworkCore;
using MTMS.Application.Interfaces;
using MTMS.Domain.Entities;
using MTMS.Infrastructure.Data;

namespace MTMS.Infrastructure.Services;

public class StationRouteService : IStationRouteService
{
    private const int MaximumResults = 500;
    private const decimal MaximumDistanceKm = 1000m;

    private readonly MTMSDbContext _context;

    public StationRouteService(MTMSDbContext context)
    {
        _context = context;
    }

    public async Task<List<StationRoute>> GetAllRoutesAsync(
        CancellationToken cancellationToken = default)
    {
        return await _context.StationRoutes
            .Include(r => r.FromStation)
            .Include(r => r.ToStation)
            .AsNoTracking()
            .OrderBy(r => r.FromStation!.StationName)
            .ThenBy(r => r.ToStation!.StationName)
            .Take(MaximumResults)
            .ToListAsync(cancellationToken);
    }

    public async Task<StationRoute?> GetRouteByIdAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        if (id <= 0)
            return null;

        return await _context.StationRoutes
            .Include(r => r.FromStation)
            .Include(r => r.ToStation)
            .AsNoTracking()
            .FirstOrDefaultAsync(
                r => r.Id == id,
                cancellationToken);
    }

    public async Task AddRouteAsync(
        StationRoute route,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(route);

        await ValidateRouteAsync(route, cancellationToken);

        bool duplicate = await _context.StationRoutes
            .AnyAsync(r =>
                (r.FromStationId == route.FromStationId &&
                 r.ToStationId == route.ToStationId) ||
                (r.FromStationId == route.ToStationId &&
                 r.ToStationId == route.FromStationId),
                cancellationToken);

        if (duplicate)
        {
            throw new InvalidOperationException(
                "A route between these stations already exists.");
        }

        _context.StationRoutes.Add(route);

        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateRouteAsync(
        StationRoute route,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(route);

        if (route.Id <= 0)
            throw new ArgumentException("Invalid route ID.");

        var existing = await _context.StationRoutes
            .FirstOrDefaultAsync(
                r => r.Id == route.Id,
                cancellationToken);

        if (existing == null)
            throw new KeyNotFoundException("Route not found.");

        await ValidateRouteAsync(route, cancellationToken);

        bool duplicate = await _context.StationRoutes
            .AnyAsync(r =>
                r.Id != route.Id &&
                ((r.FromStationId == route.FromStationId &&
                  r.ToStationId == route.ToStationId) ||
                 (r.FromStationId == route.ToStationId &&
                  r.ToStationId == route.FromStationId)),
                cancellationToken);

        if (duplicate)
        {
            throw new InvalidOperationException(
                "A route between these stations already exists.");
        }

        existing.FromStationId = route.FromStationId;
        existing.ToStationId = route.ToStationId;
        existing.DistanceKm = route.DistanceKm;
        existing.IsActive = route.IsActive;

        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task DeactivateRouteAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        if (id <= 0)
            throw new ArgumentException("Invalid route ID.");

        var route = await _context.StationRoutes
            .FirstOrDefaultAsync(
                r => r.Id == id,
                cancellationToken);

        if (route == null)
            throw new KeyNotFoundException("Route not found.");

        route.IsActive = false;

        await _context.SaveChangesAsync(cancellationToken);
    }

    private async Task ValidateRouteAsync(
        StationRoute route,
        CancellationToken cancellationToken)
    {
        if (route.FromStationId <= 0 ||
            route.ToStationId <= 0)
        {
            throw new ArgumentException(
                "Valid origin and destination stations must be selected.");
        }

        if (route.FromStationId == route.ToStationId)
        {
            throw new ArgumentException(
                "Origin and destination stations cannot be the same.");
        }

        if (route.DistanceKm <= 0 ||
            route.DistanceKm > MaximumDistanceKm)
        {
            throw new ArgumentException(
                "Route distance must be greater than zero and cannot exceed 1000 km.");
        }

        var stationIds = new[]
        {
            route.FromStationId,
            route.ToStationId
        };

        var activeStationCount = await _context.Stations
            .CountAsync(
                s => stationIds.Contains(s.Id) && s.IsActive,
                cancellationToken);

        if (activeStationCount != 2)
        {
            throw new ArgumentException(
                "Both stations must exist and be active.");
        }
    }
}
