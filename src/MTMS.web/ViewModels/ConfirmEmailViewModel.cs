using System.ComponentModel.DataAnnotations;

namespace MTMS.Web.ViewModels;

public class ConfirmEmailViewModel
{
    [Required]
    public string UserId { get; set; } = string.Empty;

    [Required]
    public string Token { get; set; } = string.Empty;
}