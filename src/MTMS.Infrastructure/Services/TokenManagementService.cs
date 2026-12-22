
using Microsoft.EntityFrameworkCore;
using MTMS.Application.Interfaces;
using MTMS.Domain.Entities;
using MTMS.Infrastructure.Data;

namespace MTMS.Infrastructure.Services;

public class TokenManagementService : ITokenManagementService
{
    private readonly MTMSDbContext _context;

    public TokenManagementService(MTMSDbContext context)
    {
        _context = context;
    }

    public async Task<List<TokenTransaction>> GetAllTokensAsync()
    {
        return await _context.TokenTransactions
            .AsNoTracking()
            .OrderByDescending(t => t.IssuedAt)
            .ToListAsync();
    }

    public async Task<TokenTransaction?> GetTokenByNumberAsync(
        string tokenNumber)
    {
        if (string.IsNullOrWhiteSpace(tokenNumber))
            return null;

        return await _context.TokenTransactions
            .AsNoTracking()
            .FirstOrDefaultAsync(t =>
                t.TokenNumber == tokenNumber.Trim());
    }

    public async Task<List<TokenTransaction>> SearchTokensAsync(
        string searchTerm)
    {
        if (string.IsNullOrWhiteSpace(searchTerm))
            return await GetAllTokensAsync();

        searchTerm = searchTerm.Trim();

        return await _context.TokenTransactions
            .AsNoTracking()
            .Where(t =>
                t.TokenNumber.Contains(searchTerm) ||
                t.OriginStationName.Contains(searchTerm) ||
                t.DestinationStationName.Contains(searchTerm))
            .OrderByDescending(t => t.IssuedAt)
            .ToListAsync();
    }
}
