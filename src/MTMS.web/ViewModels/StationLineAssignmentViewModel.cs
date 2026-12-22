
using MTMS.Domain.Entities;

namespace MTMS.Web.ViewModels;

public class StationLineAssignmentViewModel
{
    public int StationId { get; set; }

    public string StationName { get; set; } = string.Empty;

    public string StationCode { get; set; } = string.Empty;

    public List<MetroLine> AvailableLines { get; set; }
        = new();

    public List<int> SelectedLineIds { get; set; }
        = new();
}
