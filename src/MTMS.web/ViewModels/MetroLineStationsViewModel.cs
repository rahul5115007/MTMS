using MTMS.Domain.Entities;

namespace MTMS.Web.ViewModels;

public class MetroLineStationsViewModel
{
    public List<MetroLine> AvailableLines { get; set; } = new();

    public int? SelectedLineId { get; set; }

    public string SelectedLineName { get; set; } = string.Empty;

    public List<Station> Stations { get; set; } = new();
}