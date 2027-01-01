using Microsoft.EntityFrameworkCore;
using MTMS.Application.Interfaces;
using MTMS.Domain.Entities;
using MTMS.Infrastructure.Data;

namespace MTMS.Infrastructure.Services;

public class UserLoginHistoryService : IUserLoginHistoryService
{
    private readonly MTMSDbContext _context;

    public UserLoginHistoryService(MTMSDbContext context)
    {
        _context = context;
    }

    public async Task RecordAsync(
        UserLoginHistory history,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(history);

        history.LoginAtUtc = DateTime.UtcNow;

        _context.UserLoginHistories.Add(history);

        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<UserLoginHistory>> GetUserHistoryAsync(
        string userId,
        int take = 20,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userId))
            throw new ArgumentException(
                "User ID is required.",
                nameof(userId));

        take = Math.Clamp(take, 1, 100);

        return await _context.UserLoginHistories
            .AsNoTracking()
            .Where(history => history.UserId == userId)
            .OrderByDescending(history => history.LoginAtUtc)
            .Take(take)
            .ToListAsync(cancellationToken);
    }
}