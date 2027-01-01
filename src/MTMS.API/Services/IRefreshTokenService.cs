
namespace MTMS.API.Services;

public interface IRefreshTokenService
{
    Task<RefreshTokenResult> CreateAsync(
        string userId,
        Guid? familyId = null);

    Task<Guid?> GetFamilyIdAsync(
        string refreshToken);

    Task<RefreshTokenRotationResult> RotateAsync(
        string refreshToken);

    Task RevokeAsync(string refreshToken);
}
