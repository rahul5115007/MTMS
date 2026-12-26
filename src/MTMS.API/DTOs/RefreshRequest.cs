
using System.ComponentModel.DataAnnotations;

namespace MTMS.API.DTOs;

public class RefreshRequest
{
    [Required]
    public string RefreshToken { get; set; } = string.Empty;
}
