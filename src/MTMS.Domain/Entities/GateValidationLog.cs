
using System.ComponentModel.DataAnnotations;

namespace MTMS.Domain.Entities;

public class GateValidationLog
{
    public int Id { get; set; }

    [Required]
    [StringLength(50)]
    public string TokenNumber { get; set; } = string.Empty;

    public int GateStationId { get; set; }

    [Required]
    [StringLength(100)]
    public string GateStationName { get; set; } = string.Empty;

    public DateTime AttemptedAt { get; set; } = DateTime.Now;

    public bool IsSuccessful { get; set; }

    [Required]
    [StringLength(200)]
    public string ResultMessage { get; set; } = string.Empty;
}
