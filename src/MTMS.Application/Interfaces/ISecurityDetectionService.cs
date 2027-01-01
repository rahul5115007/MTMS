
using MTMS.Domain.Entities;

namespace MTMS.Application.Interfaces;

public interface ISecurityDetectionService
{
    Task DetectSuspiciousActivityAsync(
        UserLoginHistory loginHistory,
        CancellationToken cancellationToken = default);
}
