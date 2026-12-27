namespace MTMS.Application.Models.Administration;

public class AdministrationAuditLogDto
{
    public int Id { get; set; }

    public string PerformedByUserId { get; set; } = string.Empty;

    public string PerformedByEmail { get; set; } = string.Empty;

    public string TargetUserId { get; set; } = string.Empty;

    public string TargetUserEmail { get; set; } = string.Empty;

    public string Action { get; set; } = string.Empty;

    public string? Details { get; set; }

    public DateTime PerformedAt { get; set; }
}