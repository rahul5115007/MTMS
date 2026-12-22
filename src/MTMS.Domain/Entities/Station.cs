using System.ComponentModel.DataAnnotations;

namespace MTMS.Domain.Entities;

public class Station
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Station code is required.")]
    [StringLength(10, ErrorMessage = "Station code cannot exceed 10 characters.")]
    public string StationCode { get; set; } = string.Empty;

    [Required(ErrorMessage = "Station name is required.")]
    [StringLength(100, ErrorMessage = "Station name cannot exceed 100 characters.")]
    public string StationName { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public ICollection<StationLine> StationLines { get; set; }
        = new List<StationLine>();
}