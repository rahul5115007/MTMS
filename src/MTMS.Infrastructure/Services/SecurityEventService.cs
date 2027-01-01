
using Microsoft.EntityFrameworkCore;
using MTMS.Application.Interfaces;
using MTMS.Domain.Entities;
using MTMS.Infrastructure.Data;

namespace MTMS.Infrastructure.Services;

public class SecurityEventService : ISecurityEventService
{
    private readonly MTMSDbContext _context;

    public SecurityEventService(MTMSDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<SecurityEvent>> GetEventsAsync(
        bool? isResolved = null,
        CancellationToken cancellationToken = default)
    {
        var query = _context.SecurityEvents
            .AsNoTracking()
            .AsQueryable();

        if (isResolved.HasValue)
        {
            query = query.Where(
                securityEvent => securityEvent.IsResolved == isResolved.Value);
        }

        return await query
            .OrderByDescending(securityEvent => securityEvent.OccurredAtUtc)
            .Take(500)
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> MarkAsResolvedAsync(
        long eventId,
        CancellationToken cancellationToken = default)
    {
        var securityEvent = await _context.SecurityEvents
            .FirstOrDefaultAsync(
                item => item.Id == eventId,
                cancellationToken);

        if (securityEvent == null)
            return false;

        if (securityEvent.IsResolved)
            return true;

        securityEvent.IsResolved = true;
        securityEvent.ResolvedAtUtc = DateTime.UtcNow;

        await _context.SaveChangesAsync(cancellationToken);

        return true;
    }
}
