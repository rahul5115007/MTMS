
using MTMS.Infrastructure.Identity;

namespace MTMS.API.Services;

public interface IJwtTokenService
{
    Task<(string Token, DateTime ExpiresAt)>
        CreateAccessTokenAsync(
            ApplicationUser user,
            Guid sessionId);
}
