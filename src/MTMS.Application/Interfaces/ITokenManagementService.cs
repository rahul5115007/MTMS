
using MTMS.Domain.Entities;

namespace MTMS.Application.Interfaces;

public interface ITokenManagementService
{
    Task<List<TokenTransaction>> GetAllTokensAsync();

    Task<TokenTransaction?> GetTokenByNumberAsync(
        string tokenNumber);

    Task<List<TokenTransaction>> SearchTokensAsync(
        string searchTerm);
}
