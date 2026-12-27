
using Microsoft.EntityFrameworkCore;
using MTMS.Application.Interfaces;
using MTMS.Domain.Entities;
using MTMS.Infrastructure.Data;

namespace MTMS.Infrastructure.Services;

public class StationRouteService : IStationRouteService
{
    private readonly MTMSDbContext _context;

    public StationRouteService(MTMSDbContext context)
    {
        _context = context;
    }

    public async Task<List<StationRoute>> GetAllRoutesAsync()
    {
        return await _context.StationRoutes
            .Include(r => r.FromStation)
            .Include(r => r.ToStation)
            .AsNoTracking()
            .OrderBy(r => r.FromStation!.StationName)
            .ToListAsync();
    }

    public async Task<StationRoute?> GetRouteByIdAsync(int id)
    {
        return await _context.StationRoutes
            .Include(r => r.FromStation)
            .Include(r => r.ToStation)
            .FirstOrDefaultAsync(r => r.Id == id);
    }

    public async Task AddRouteAsync(StationRoute route)
    {
        await ValidateRouteAsync(route);

        bool duplicate = await _context.StationRoutes
            .AnyAsync(r =>
                (r.FromStationId == route.FromStationId &&
                 r.ToStationId == route.ToStationId) ||
                (r.FromStationId == route.ToStationId &&
                 r.ToStationId == route.FromStationId));

        if (duplicate)
        {
            throw new InvalidOperationException(
                "A route between these stations already exists.");
        }

        _context.StationRoutes.Add(route);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateRouteAsync(StationRoute route)
    {
        var existing = await _context.StationRoutes
            .FirstOrDefaultAsync(r => r.Id == route.Id);

        if (existing == null)
        {
            throw new KeyNotFoundException("Route not found.");
        }

        await ValidateRouteAsync(route);

        bool duplicate = await _context.StationRoutes
            .AnyAsync(r =>
                r.Id != route.Id &&
                ((r.FromStationId == route.FromStationId &&
                  r.ToStationId == route.ToStationId) ||
                 (r.FromStationId == route.ToStationId &&
                  r.ToStationId == route.FromStationId)));

        if (duplicate)
        {
            throw new InvalidOperationException(
                "A route between these stations already exists.");
        }

        existing.FromStationId = route.FromStationId;
        existing.ToStationId = route.ToStationId;
        existing.DistanceKm = route.DistanceKm;
        existing.IsActive = route.IsActive;

        await _context.SaveChangesAsync();
    }

    public async Task DeactivateRouteAsync(int id)
    {
        var route = await _context.StationRoutes.FindAsync(id);

        if (route == null)
        {
            throw new KeyNotFoundException("Route not found.");
        }

        route.IsActive = false;

        await _context.SaveChangesAsync();
    }

    private async Task ValidateRouteAsync(StationRoute route)
    {
        if (route.FromStationId <= 0 ||
            route.ToStationId <= 0)
        {
            throw new InvalidOperationException(
                "Valid origin and destination stations must be selected.");
        }

        if (route.FromStationId == route.ToStationId)
        {
            throw new InvalidOperationException(
                "Origin and destination stations cannot be the same.");
        }

        if (route.DistanceKm <= 0 ||
            route.DistanceKm > 1000)
        {
            throw new InvalidOperationException(
                "Route distance must be greater than zero and cannot exceed 1000 km.");
        }

        var stationIds = new[]
        {
            route.FromStationId,
            route.ToStationId
        };

        var activeStationCount = await _context.Stations
            .CountAsync(s =>
                stationIds.Contains(s.Id) &&
                s.IsActive);

        if (activeStationCount != 2)
        {
            throw new InvalidOperationException(
                "Both stations must exist and be active.");
        }
    }
}
