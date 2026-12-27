using System.ComponentModel.DataAnnotations;

namespace MTMS.API.DTOs;

public class ConfirmMfaEnrollmentRequest
{
    [Required]
    [RegularExpression(@"^\d{6}$")]
    public string Code { get; set; } = string.Empty;
}