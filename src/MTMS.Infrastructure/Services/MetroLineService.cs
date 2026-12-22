using Microsoft.EntityFrameworkCore;
using MTMS.Application.Interfaces;
using MTMS.Domain.Entities;
using MTMS.Infrastructure.Data;

namespace MTMS.Infrastructure.Services;

public class MetroLineService : IMetroLineService
{
    private readonly MTMSDbContext _context;

    public MetroLineService(MTMSDbContext context)
    {
        _context = context;
    }

    public async Task<List<MetroLine>> GetAllLinesAsync()
    {
        return await _context.MetroLines
            .AsNoTracking()
            .OrderBy(l => l.LineName)
            .ToListAsync();
    }

    public async Task<MetroLine?> GetLineByIdAsync(int id)
    {
        return await _context.MetroLines
            .AsNoTracking()
            .FirstOrDefaultAsync(l => l.Id == id);
    }

    public async Task AddLineAsync(MetroLine metroLine)
    {
        metroLine.LineCode = metroLine.LineCode.Trim().ToUpperInvariant();
        metroLine.LineName = metroLine.LineName.Trim();

        bool exists = await _context.MetroLines
            .AnyAsync(l => l.LineCode == metroLine.LineCode);

        if (exists)
            throw new InvalidOperationException(
                "This metro line code already exists.");

        await _context.MetroLines.AddAsync(metroLine);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateLineAsync(MetroLine metroLine)
    {
        var existingLine = await _context.MetroLines
            .FindAsync(metroLine.Id);

        if (existingLine == null)
            throw new KeyNotFoundException("Metro line not found.");

        string lineCode = metroLine.LineCode.Trim().ToUpperInvariant();

        bool duplicateExists = await _context.MetroLines
            .AnyAsync(l => l.LineCode == lineCode && l.Id != metroLine.Id);

        if (duplicateExists)
            throw new InvalidOperationException(
                "This metro line code already exists.");

        existingLine.LineCode = lineCode;
        existingLine.LineName = metroLine.LineName.Trim();
        existingLine.IsActive = metroLine.IsActive;

        await _context.SaveChangesAsync();
    }

    public async Task DeactivateLineAsync(int id)
    {
        var line = await _context.MetroLines.FindAsync(id);

        if (line == null)
            throw new KeyNotFoundException("Metro line not found.");

        line.IsActive = false;

        await _context.SaveChangesAsync();
    }

    public async Task<List<MetroLine>> SearchLinesAsync(string searchTerm)
    {
        searchTerm = searchTerm.Trim();

        return await _context.MetroLines
            .AsNoTracking()
            .Where(l =>
                l.LineName.Contains(searchTerm) ||
                l.LineCode.Contains(searchTerm))
            .OrderBy(l => l.LineName)
            .ToListAsync();
    }
}