using System.ComponentModel.DataAnnotations;

namespace MTMS.Domain.Entities;

public class HolidayCalendar
{
    public int Id { get; set; }

    [Required]
    [StringLength(100)]
    public string HolidayName { get; set; } = string.Empty;

    public DateTime HolidayDate { get; set; }

    [StringLength(50)]
    public string HolidayType { get; set; } = "National";

    public bool IsActive { get; set; } = true;
}