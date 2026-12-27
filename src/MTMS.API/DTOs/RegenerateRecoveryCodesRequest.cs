using System.ComponentModel.DataAnnotations;

namespace MTMS.API.DTOs;

public class RegenerateRecoveryCodesRequest
{
    [Required]
    [RegularExpression(
        @"^\d{6}$",
        ErrorMessage = "Authenticator code must contain exactly 6 digits.")]
    public string AuthenticatorCode { get; set; } = string.Empty;
}