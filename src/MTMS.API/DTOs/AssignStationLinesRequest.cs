
using System.ComponentModel.DataAnnotations;

namespace MTMS.API.DTOs;

public class AssignStationLinesRequest
{
    [Required]
    [MinLength(1)]
    public List<int> MetroLineIds { get; set; } = [];
}
