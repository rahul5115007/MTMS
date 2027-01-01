
using MTMS.Domain.Entities;

namespace MTMS.Application.Interfaces;

public interface ISecurityEventService
{
    Task<IReadOnlyList<SecurityEvent>> GetEventsAsync(
        bool? isResolved = null,
        CancellationToken cancellationToken = default);

    Task<bool> MarkAsResolvedAsync(
        long eventId,
        CancellationToken cancellationToken = default);
}
