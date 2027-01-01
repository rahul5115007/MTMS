
using Microsoft.EntityFrameworkCore;
using MTMS.Application.Interfaces;
using MTMS.Domain.Entities;
using MTMS.Infrastructure.Data;

namespace MTMS.Infrastructure.Services;

public class StationLineService : IStationLineService
{
    private const int MaximumResults = 100;
    private const int MaximumLinesPerStation = 20;

    private readonly MTMSDbContext _context;

    public StationLineService(MTMSDbContext context)
    {
        _context = context;
    }

    public async Task<List<Station>> GetAllStationsWithLinesAsync(
        CancellationToken cancellationToken = default)
    {
        return await _context.Stations
            .Include(s => s.StationLines)
                .ThenInclude(sl => sl.MetroLine)
            .AsNoTracking()
            .OrderBy(s => s.StationName)
            .Take(MaximumResults)
            .ToListAsync(cancellationToken);
    }

    public async Task<Station?> GetStationWithLinesAsync(
        int stationId,
        CancellationToken cancellationToken = default)
    {
        if (stationId <= 0)
            return null;

        return await _context.Stations
            .Include(s => s.StationLines)
                .ThenInclude(sl => sl.MetroLine)
            .AsNoTracking()
            .FirstOrDefaultAsync(
                s => s.Id == stationId,
                cancellationToken);
    }

    public async Task AssignLinesToStationAsync(
        int stationId,
        List<int> metroLineIds,
        CancellationToken cancellationToken = default)
    {
        if (stationId <= 0)
        {
            throw new ArgumentException(
                "Invalid station ID.");
        }

        if (metroLineIds == null || metroLineIds.Count == 0)
        {
            throw new ArgumentException(
                "At least one metro line must be selected.");
        }

        metroLineIds = metroLineIds.Distinct().ToList();

        if (metroLineIds.Count > MaximumLinesPerStation)
        {
            throw new ArgumentException(
                $"A station cannot have more than {MaximumLinesPerStation} line assignments.");
        }

        if (metroLineIds.Any(id => id <= 0))
        {
            throw new ArgumentException(
                "Invalid metro line selection.");
        }

        var stationExists = await _context.Stations
            .AnyAsync(
                s => s.Id == stationId && s.IsActive,
                cancellationToken);

        if (!stationExists)
        {
            throw new KeyNotFoundException(
                "Station does not exist or is inactive.");
        }

        var activeLineIds = await _context.MetroLines
            .Where(l =>
                metroLineIds.Contains(l.Id) &&
                l.IsActive)
            .Select(l => l.Id)
            .ToListAsync(cancellationToken);

        if (activeLineIds.Count != metroLineIds.Count)
        {
            throw new ArgumentException(
                "One or more selected metro lines are invalid or inactive.");
        }

        await using var transaction =
            await _context.Database.BeginTransactionAsync(
                cancellationToken);

        try
        {
            var existingAssignments = await _context.StationLines
                .Where(sl => sl.StationId == stationId)
                .ToListAsync(cancellationToken);

            _context.StationLines.RemoveRange(existingAssignments);

            foreach (var lineId in activeLineIds)
            {
                _context.StationLines.Add(new StationLine
                {
                    StationId = stationId,
                    MetroLineId = lineId
                });
            }

            await _context.SaveChangesAsync(cancellationToken);

            await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(CancellationToken.None);
            throw;
        }
    }

    public async Task<List<Station>> GetStationsByLineAsync(
        int metroLineId,
        CancellationToken cancellationToken = default)
    {
        if (metroLineId <= 0)
            return new List<Station>();

        return await _context.StationLines
            .Where(sl =>
                sl.MetroLineId == metroLineId &&
                sl.Station.IsActive &&
                sl.MetroLine.IsActive)
            .Select(sl => sl.Station)
            .AsNoTracking()
            .OrderBy(s => s.StationName)
            .Take(MaximumResults)
            .ToListAsync(cancellationToken);
    }

    public async Task<List<Station>> GetInterchangeStationsAsync(
        CancellationToken cancellationToken = default)
    {
        return await _context.Stations
            .Where(s =>
                s.IsActive &&
                s.StationLines.Count(
                    sl => sl.MetroLine.IsActive) >= 2)
            .Include(s => s.StationLines)
                .ThenInclude(sl => sl.MetroLine)
            .AsNoTracking()
            .OrderBy(s => s.StationName)
            .Take(MaximumResults)
            .ToListAsync(cancellationToken);
    }
}
