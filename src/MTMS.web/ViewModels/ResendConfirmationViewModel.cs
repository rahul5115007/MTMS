using System.ComponentModel.DataAnnotations;

namespace MTMS.Web.ViewModels;

public class ResendConfirmationViewModel
{
    [Required]
    [EmailAddress]
    [StringLength(256)]
    public string Email { get; set; } = string.Empty;
}