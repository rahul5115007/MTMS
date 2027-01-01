using Microsoft.EntityFrameworkCore;
using MTMS.Application.Interfaces;
using MTMS.Domain.Entities;
using MTMS.Infrastructure.Data;

namespace MTMS.Infrastructure.Services;

public class TokenManagementService : ITokenManagementService
{
    private const int DefaultPageSize = 20;
    private const int MaximumPageSize = 100;

    private readonly MTMSDbContext _context;

    public TokenManagementService(MTMSDbContext context)
    {
        _context = context;
    }

    public async Task<List<TokenTransaction>> GetAllTokensAsync(
        int page = 1,
        int pageSize = DefaultPageSize,
        CancellationToken cancellationToken = default)
    {
        ValidatePagination(ref page, ref pageSize);

        return await _context.TokenTransactions
            .AsNoTracking()
            .OrderByDescending(t => t.IssuedAt)
            .ThenByDescending(t => t.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
    }

    public async Task<TokenTransaction?> GetTokenByNumberAsync(
        string tokenNumber,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(tokenNumber))
            return null;

        tokenNumber = tokenNumber.Trim();

        if (tokenNumber.Length > 50)
            return null;

        return await _context.TokenTransactions
            .AsNoTracking()
            .FirstOrDefaultAsync(
                t => t.TokenNumber == tokenNumber,
                cancellationToken);
    }

    public async Task<List<TokenTransaction>> SearchTokensAsync(
        string searchTerm,
        int page = 1,
        int pageSize = DefaultPageSize,
        CancellationToken cancellationToken = default)
    {
        ValidatePagination(ref page, ref pageSize);

        if (string.IsNullOrWhiteSpace(searchTerm))
        {
            return await GetAllTokensAsync(
                page,
                pageSize,
                cancellationToken);
        }

        searchTerm = searchTerm.Trim();

        if (searchTerm.Length > 100)
            return new List<TokenTransaction>();

        return await _context.TokenTransactions
            .AsNoTracking()
            .Where(t =>
                t.TokenNumber.Contains(searchTerm) ||
                t.OriginStationName.Contains(searchTerm) ||
                t.DestinationStationName.Contains(searchTerm))
            .OrderByDescending(t => t.IssuedAt)
            .ThenByDescending(t => t.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
    }

    private static void ValidatePagination(
        ref int page,
        ref int pageSize)
    {
        if (page < 1)
            page = 1;

        if (pageSize < 1)
            pageSize = DefaultPageSize;

        if (pageSize > MaximumPageSize)
            pageSize = MaximumPageSize;
    }
}