
using System.ComponentModel.DataAnnotations;

namespace MTMS.API.DTOs;

public class UpdateHolidayRequest
{
    [Required]
    [StringLength(100)]
    public string HolidayName { get; set; } = string.Empty;

    [Required]
    public DateTime HolidayDate { get; set; }

    [Required]
    [StringLength(50)]
    public string HolidayType { get; set; } = "National";

    public bool IsActive { get; set; } = true;
}
