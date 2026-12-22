using System.Linq;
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

    //public async Task AddStationAsync(Station station)
    //{
    //    await _context.Stations.AddAsync(station);
    //    await _context.SaveChangesAsync();
    //}

    public async Task AddStationAsync(Station station)
    {
        var stationCode = station.StationCode.Trim();

        var exists = await _context.Stations
            .AnyAsync(s => s.StationCode == stationCode);

        if (exists)
            throw new InvalidOperationException(
                "This station code already exists.");

        station.StationCode = stationCode;

        await _context.Stations.AddAsync(station);
        await _context.SaveChangesAsync();
    }
    public async Task UpdateStationAsync(Station station)
    {
        var existingStation = await _context.Stations
            .FindAsync(station.Id);

        if (existingStation == null)
            throw new KeyNotFoundException("Station not found.");

        existingStation.StationCode = station.StationCode;
        existingStation.StationName = station.StationName;
        //existingStation.LineName = station.LineName;
        existingStation.IsActive = station.IsActive;

        await _context.SaveChangesAsync();
    }

    public async Task DeactivateStationAsync(int id)
    {
        var station = await _context.Stations.FindAsync(id);

        if (station == null)
            throw new KeyNotFoundException("Station not found.");

        station.IsActive = false;

        await _context.SaveChangesAsync();
    }

    //public Task<List<Station>> SearchStationsAsync(string searchTerm)
    //{
    //    throw new NotImplementedException();
    //}

    public async Task<List<Station>> SearchStationsAsync(string searchTerm)
    {
        return await _context.Stations
            .AsNoTracking()
            .Where(s =>
                s.StationName.Contains(searchTerm) ||
                s.StationCode.Contains(searchTerm))
            .ToListAsync();
    }


}
