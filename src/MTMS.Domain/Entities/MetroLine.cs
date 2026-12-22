using System.ComponentModel.DataAnnotations;

namespace MTMS.Domain.Entities;

public class MetroLine
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Line code is required.")]
    [StringLength(10)]
    public string LineCode { get; set; } = string.Empty;

    [Required(ErrorMessage = "Line name is required.")]
    [StringLength(100)]
    public string LineName { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public ICollection<StationLine> StationLines { get; set; }
        = new List<StationLine>();
}