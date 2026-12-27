
using System.ComponentModel.DataAnnotations;

namespace MTMS.API.DTOs;

public class GateValidationRequest
{
    [Required]
    [StringLength(50)]
    public string TokenNumber { get; set; } = string.Empty;

    [Range(1, int.MaxValue)]
    public int GateStationId { get; set; }
}
