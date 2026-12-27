
using Microsoft.EntityFrameworkCore;
using MTMS.Application.Interfaces;
using MTMS.Infrastructure.Data;

namespace MTMS.Infrastructure.Services;

public class TotpReplayProtectionService : ITotpReplayProtectionService
{
    private readonly MTMSDbContext _context;

    public TotpReplayProtectionService(MTMSDbContext context)
    {
        _context = context;
    }

    public async Task<bool> TryAcceptAsync(
        string userId,
        long timeStep,
        CancellationToken cancellationToken = default)
    {
        var updatedRows = await _context.Users
            .Where(user =>
                user.Id == userId &&
                (user.LastUsedTotpStep == null ||
                 user.LastUsedTotpStep < timeStep))
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(
                    user => user.LastUsedTotpStep,
                    (long?)timeStep),
                cancellationToken);

        return updatedRows == 1;
    }
}
