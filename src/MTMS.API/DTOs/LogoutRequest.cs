
using System.ComponentModel.DataAnnotations;

namespace MTMS.API.DTOs;

public class LogoutRequest
{
    [Required]
    public string RefreshToken { get; set; } = string.Empty;
}
 