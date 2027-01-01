
using Microsoft.EntityFrameworkCore;
using MTMS.Application.Interfaces;
using MTMS.Domain.Entities;
using MTMS.Infrastructure.Data;

namespace MTMS.Infrastructure.Services;

public class MetroLineService : IMetroLineService
{
    private const int MaximumSearchLength = 100;
    private const int MaximumSearchResults = 100;

    private readonly MTMSDbContext _context;

    public MetroLineService(MTMSDbContext context)
    {
        _context = context;
    }

    public async Task<List<MetroLine>> GetAllLinesAsync(
        CancellationToken cancellationToken = default)
    {
        return await _context.MetroLines
            .AsNoTracking()
            .OrderBy(l => l.LineName)
            .Take(MaximumSearchResults)
            .ToListAsync(cancellationToken);
    }

    public async Task<MetroLine?> GetLineByIdAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        if (id <= 0)
            return null;

        return await _context.MetroLines
            .AsNoTracking()
            .FirstOrDefaultAsync(
                l => l.Id == id,
                cancellationToken);
    }

    public async Task AddLineAsync(
        MetroLine metroLine,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(metroLine);

        ValidateMetroLine(metroLine);

        metroLine.LineCode = NormalizeLineCode(metroLine.LineCode);
        metroLine.LineName = metroLine.LineName.Trim();

        bool exists = await _context.MetroLines
            .AnyAsync(
                l => l.LineCode == metroLine.LineCode,
                cancellationToken);

        if (exists)
        {
            throw new InvalidOperationException(
                "This metro line code already exists.");
        }

        await _context.MetroLines.AddAsync(
            metroLine,
            cancellationToken);

        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateLineAsync(
        MetroLine metroLine,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(metroLine);

        if (metroLine.Id <= 0)
            throw new ArgumentException("Invalid metro line ID.");

        ValidateMetroLine(metroLine);

        var existingLine = await _context.MetroLines
            .FirstOrDefaultAsync(
                l => l.Id == metroLine.Id,
                cancellationToken);

        if (existingLine == null)
            throw new KeyNotFoundException("Metro line not found.");

        string lineCode = NormalizeLineCode(metroLine.LineCode);

        bool duplicateExists = await _context.MetroLines
            .AnyAsync(
                l => l.LineCode == lineCode &&
                     l.Id != metroLine.Id,
                cancellationToken);

        if (duplicateExists)
        {
            throw new InvalidOperationException(
                "This metro line code already exists.");
        }

        existingLine.LineCode = lineCode;
        existingLine.LineName = metroLine.LineName.Trim();
        existingLine.IsActive = metroLine.IsActive;

        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task DeactivateLineAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        if (id <= 0)
            throw new ArgumentException("Invalid metro line ID.");

        var line = await _context.MetroLines
            .FirstOrDefaultAsync(
                l => l.Id == id,
                cancellationToken);

        if (line == null)
            throw new KeyNotFoundException("Metro line not found.");

        line.IsActive = false;

        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<List<MetroLine>> SearchLinesAsync(
        string searchTerm,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(searchTerm))
            return new List<MetroLine>();

        searchTerm = searchTerm.Trim();

        if (searchTerm.Length > MaximumSearchLength)
        {
            throw new ArgumentException(
                $"Search term cannot exceed {MaximumSearchLength} characters.");
        }

        return await _context.MetroLines
            .AsNoTracking()
            .Where(l =>
                l.LineName.Contains(searchTerm) ||
                l.LineCode.Contains(searchTerm))
            .OrderBy(l => l.LineName)
            .Take(MaximumSearchResults)
            .ToListAsync(cancellationToken);
    }

    private static string NormalizeLineCode(string lineCode)
    {
        return lineCode.Trim().ToUpperInvariant();
    }

    private static void ValidateMetroLine(MetroLine metroLine)
    {
        if (string.IsNullOrWhiteSpace(metroLine.LineCode))
            throw new ArgumentException("Metro line code is required.");

        if (metroLine.LineCode.Trim().Length > 10)
        {
            throw new ArgumentException(
                "Metro line code cannot exceed 10 characters.");
        }

        if (string.IsNullOrWhiteSpace(metroLine.LineName))
            throw new ArgumentException("Metro line name is required.");

        if (metroLine.LineName.Trim().Length > 100)
        {
            throw new ArgumentException(
                "Metro line name cannot exceed 100 characters.");
        }
    }
}
