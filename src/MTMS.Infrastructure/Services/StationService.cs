using Microsoft.EntityFrameworkCore;
using MTMS.Application.Interfaces;
using MTMS.Domain.Entities;
using MTMS.Infrastructure.Data;

namespace MTMS.Infrastructure.Services;

public class StationService : IStationService
{
    private readonly MTMSDbContext _context;

    public StationService(MTMSDbContext context)
    {
        _context = context;
    }

    public async Task<List<Station>> GetAllStationsAsync()
    {
        return await _context.Stations
            .AsNoTracking()
            .ToListAsync();
    }

    public async Task<Station?> GetStationByIdAsync(int id)
    {
        return await _context.Stations
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == id);
    }

    public async Task AddStationAsync(Station station)
    {
        var stationCode = station.StationCode.Trim();

        var exists = await _context.Stations
            .AnyAsync(s => s.StationCode == stationCode);

        if (exists)
        {
            throw new InvalidOperationException(
                "This station code already exists.");
        }

        station.StationCode = stationCode;
        station.StationName = station.StationName.Trim();

        await _context.Stations.AddAsync(station);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateStationAsync(Station station)
    {
        var existingStation = await _context.Stations
            .FindAsync(station.Id);

        if (existingStation == null)
        {
            throw new KeyNotFoundException("Station not found.");
        }

        var stationCode = station.StationCode.Trim();

        var duplicateExists = await _context.Stations
            .AnyAsync(s =>
                s.Id != station.Id &&
                s.StationCode == stationCode);

        if (duplicateExists)
        {
            throw new InvalidOperationException(
                "This station code already exists.");
        }

        existingStation.StationCode = stationCode;
        existingStation.StationName = station.StationName.Trim();
        existingStation.IsActive = station.IsActive;

        await _context.SaveChangesAsync();
    }

    public async Task DeactivateStationAsync(int id)
    {
        var station = await _context.Stations.FindAsync(id);

        if (station == null)
        {
            throw new KeyNotFoundException("Station not found.");
        }

        station.IsActive = false;

        await _context.SaveChangesAsync();
    }

    public async Task<List<Station>> SearchStationsAsync(
        string searchTerm)
    {
        return await _context.Stations
            .AsNoTracking()
            .Where(s =>
                s.StationName.Contains(searchTerm) ||
                s.StationCode.Contains(searchTerm))
            .ToListAsync();
    }
}