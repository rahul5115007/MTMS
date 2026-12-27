using System.ComponentModel.DataAnnotations;

namespace MTMS.API.DTOs;

public class UpdateStationRequest
{
    [Required]
    [StringLength(10)]
    public string StationCode { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string StationName { get; set; } = string.Empty;

    public bool IsActive { get; set; }
}