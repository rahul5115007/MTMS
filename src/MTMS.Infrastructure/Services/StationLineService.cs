
using Microsoft.EntityFrameworkCore;
using MTMS.Application.Interfaces;
using MTMS.Domain.Entities;
using MTMS.Infrastructure.Data;

namespace MTMS.Infrastructure.Services;

public class StationLineService : IStationLineService
{
    private readonly MTMSDbContext _context;

    public StationLineService(MTMSDbContext context)
    {
        _context = context;
    }

    public async Task<List<Station>> GetAllStationsWithLinesAsync()
    {
        return await _context.Stations
            .Include(s => s.StationLines)
                .ThenInclude(sl => sl.MetroLine)
            .AsNoTracking()
            .OrderBy(s => s.StationName)
            .ToListAsync();
    }

    public async Task<Station?> GetStationWithLinesAsync(int stationId)
    {
        return await _context.Stations
            .Include(s => s.StationLines)
                .ThenInclude(sl => sl.MetroLine)
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == stationId);
    }

    public async Task AssignLinesToStationAsync(
        int stationId,
        List<int> metroLineIds)
    {
        if (metroLineIds == null)
        {
            throw new InvalidOperationException(
                "Metro line selection is required.");
        }

        var station = await _context.Stations
            .FirstOrDefaultAsync(s =>
                s.Id == stationId && s.IsActive);

        if (station == null)
        {
            throw new InvalidOperationException(
                "Station does not exist or is inactive.");
        }

        metroLineIds = metroLineIds.Distinct().ToList();

        if (metroLineIds.Any(id => id <= 0))
        {
            throw new InvalidOperationException(
                "Invalid metro line selection.");
        }

        var activeLineIds = await _context.MetroLines
            .Where(l =>
                metroLineIds.Contains(l.Id) &&
                l.IsActive)
            .Select(l => l.Id)
            .ToListAsync();

        if (activeLineIds.Count != metroLineIds.Count)
        {
            throw new InvalidOperationException(
                "One or more selected metro lines are invalid or inactive.");
        }

        await using var transaction =
            await _context.Database.BeginTransactionAsync();

        try
        {
            var existingAssignments = await _context.StationLines
                .Where(sl => sl.StationId == stationId)
                .ToListAsync();

            _context.StationLines.RemoveRange(existingAssignments);

            foreach (var lineId in activeLineIds)
            {
                _context.StationLines.Add(new StationLine
                {
                    StationId = stationId,
                    MetroLineId = lineId
                });
            }

            await _context.SaveChangesAsync();

            await transaction.CommitAsync();
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<List<Station>> GetStationsByLineAsync(int metroLineId)
    {
        return await _context.StationLines
            .Where(sl =>
                sl.MetroLineId == metroLineId &&
                sl.Station.IsActive &&
                sl.MetroLine.IsActive)
            .Select(sl => sl.Station)
            .AsNoTracking()
            .OrderBy(s => s.StationName)
            .ToListAsync();
    }

    public async Task<List<Station>> GetInterchangeStationsAsync()
    {
        return await _context.Stations
            .Where(s =>
                s.IsActive &&
                s.StationLines.Count(sl => sl.MetroLine.IsActive) >= 2)
            .Include(s => s.StationLines)
                .ThenInclude(sl => sl.MetroLine)
            .AsNoTracking()
            .OrderBy(s => s.StationName)
            .ToListAsync();
    }
}
