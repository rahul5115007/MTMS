using MTMS.Application.Models.Administration;

namespace MTMS.Application.Interfaces;

public interface IAdministrationService
{
    Task<List<AdministrationUserDto>> GetUsersAsync();

    Task<AdministrationResult<AdministrationUserDto>>
        GetUserByIdAsync(string id);

    Task<AdministrationResult<AdministrationUserDto>>
        CreateUserAsync(
            CreateAdministrationUserCommand command,
            string performedByUserId);

    Task<AdministrationResult<AdministrationUserDto>>
        SetUserActiveAsync(
            string targetUserId,
            bool isActive,
            string performedByUserId);

    Task<PagedResult<AdministrationAuditLogDto>>
        GetAuditLogsAsync(
            string? performedByEmail,
            string? targetUserEmail,
            string? action,
            DateTime? fromDate,
            DateTime? toDate,
            int page,
            int pageSize);
}