using MTMS.Domain.Entities;

namespace MTMS.Application.Interfaces;

public interface ITokenManagementService
{
    Task<List<TokenTransaction>> GetAllTokensAsync(
        int page = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default);

    Task<TokenTransaction?> GetTokenByNumberAsync(
        string tokenNumber,
        CancellationToken cancellationToken = default);

    Task<List<TokenTransaction>> SearchTokensAsync(
        string searchTerm,
        int page = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default);
}