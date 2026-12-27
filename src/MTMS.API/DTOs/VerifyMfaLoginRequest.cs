using System.ComponentModel.DataAnnotations;

namespace MTMS.API.DTOs;

public class VerifyMfaLoginRequest
{
    [Required]
    public string ChallengeToken { get; set; } = string.Empty;

    [Required]
    public string Code { get; set; } = string.Empty;
}