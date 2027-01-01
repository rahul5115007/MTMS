
using Microsoft.EntityFrameworkCore;
using MTMS.Application.Interfaces;
using MTMS.Domain.Entities;
using MTMS.Infrastructure.Data;

namespace MTMS.Infrastructure.Services;

public class StationService : IStationService
{
    private const int MaximumSearchLength = 100;
    private const int MaximumSearchResults = 100;

    private readonly MTMSDbContext _context;

    public StationService(MTMSDbContext context)
    {
        _context = context;
    }

    public async Task<List<Station>> GetAllStationsAsync(
        CancellationToken cancellationToken = default)
    {
        return await _context.Stations
            .AsNoTracking()
            .OrderBy(s => s.StationName)
            .Take(MaximumSearchResults)
            .ToListAsync(cancellationToken);
    }

    public async Task<Station?> GetStationByIdAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        if (id <= 0)
            return null;

        return await _context.Stations
            .AsNoTracking()
            .FirstOrDefaultAsync(
                s => s.Id == id,
                cancellationToken);
    }

    public async Task AddStationAsync(
        Station station,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(station);

        ValidateStation(station);

        var stationCode = station.StationCode.Trim();

        var exists = await _context.Stations
            .AnyAsync(
                s => s.StationCode == stationCode,
                cancellationToken);

        if (exists)
        {
            throw new InvalidOperationException(
                "This station code already exists.");
        }

        station.StationCode = stationCode;
        station.StationName = station.StationName.Trim();

        await _context.Stations.AddAsync(
            station,
            cancellationToken);

        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateStationAsync(
        Station station,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(station);

        if (station.Id <= 0)
        {
            throw new ArgumentException("Invalid station ID.");
        }

        ValidateStation(station);

        var existingStation = await _context.Stations
            .FirstOrDefaultAsync(
                s => s.Id == station.Id,
                cancellationToken);

        if (existingStation == null)
        {
            throw new KeyNotFoundException("Station not found.");
        }

        var stationCode = station.StationCode.Trim();

        var duplicateExists = await _context.Stations
            .AnyAsync(
                s => s.Id != station.Id &&
                     s.StationCode == stationCode,
                cancellationToken);

        if (duplicateExists)
        {
            throw new InvalidOperationException(
                "This station code already exists.");
        }

        existingStation.StationCode = stationCode;
        existingStation.StationName = station.StationName.Trim();
        existingStation.IsActive = station.IsActive;

        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task DeactivateStationAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        if (id <= 0)
        {
            throw new ArgumentException("Invalid station ID.");
        }

        var station = await _context.Stations
            .FirstOrDefaultAsync(
                s => s.Id == id,
                cancellationToken);

        if (station == null)
        {
            throw new KeyNotFoundException("Station not found.");
        }

        station.IsActive = false;

        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<List<Station>> SearchStationsAsync(
        string searchTerm,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(searchTerm))
        {
            return new List<Station>();
        }

        searchTerm = searchTerm.Trim();

        if (searchTerm.Length > MaximumSearchLength)
        {
            throw new ArgumentException(
                $"Search term cannot exceed {MaximumSearchLength} characters.");
        }

        return await _context.Stations
            .AsNoTracking()
            .Where(s =>
                s.StationName.Contains(searchTerm) ||
                s.StationCode.Contains(searchTerm))
            .OrderBy(s => s.StationName)
            .Take(MaximumSearchResults)
            .ToListAsync(cancellationToken);
    }

    private static void ValidateStation(Station station)
    {
        if (string.IsNullOrWhiteSpace(station.StationCode))
        {
            throw new ArgumentException(
                "Station code is required.");
        }

        if (station.StationCode.Trim().Length > 10)
        {
            throw new ArgumentException(
                "Station code cannot exceed 10 characters.");
        }

        if (string.IsNullOrWhiteSpace(station.StationName))
        {
            throw new ArgumentException(
                "Station name is required.");
        }

        if (station.StationName.Trim().Length > 100)
        {
            throw new ArgumentException(
                "Station name cannot exceed 100 characters.");
        }
    }
}
