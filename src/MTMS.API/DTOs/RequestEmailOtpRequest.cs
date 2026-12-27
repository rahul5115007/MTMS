using System.ComponentModel.DataAnnotations;

namespace MTMS.API.DTOs;

public class RequestEmailOtpRequest
{
    [Required]
    [EmailAddress]
    [MaxLength(256)]
    public string Email { get; set; } = string.Empty;
}