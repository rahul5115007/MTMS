
using MTMS.Domain.Entities;

namespace MTMS.Web.ViewModels;

public class AuditLogViewModel
{
    public string? PerformedByEmail { get; set; }

    public string? TargetUserEmail { get; set; }

    public string? Action { get; set; }

    public DateTime? FromDate { get; set; }

    public DateTime? ToDate { get; set; }

    public List<UserAuditLog> Logs { get; set; } = new();

    public int CurrentPage { get; set; } = 1;

    public int PageSize { get; set; } = 20;

    public int TotalRecords { get; set; }

    public int TotalPages { get; set; }
}
