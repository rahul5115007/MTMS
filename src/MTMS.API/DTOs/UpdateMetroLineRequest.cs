using System.ComponentModel.DataAnnotations;

namespace MTMS.API.DTOs;

public class UpdateMetroLineRequest
{
    [Required]
    [StringLength(10)]
    public string LineCode { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string LineName { get; set; } = string.Empty;

    public bool IsActive { get; set; }
}