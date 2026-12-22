using Microsoft.AspNetCore.Mvc.Rendering;
using MTMS.Domain.Models;

namespace MTMS.Web.ViewModels;

public class RouteCalculationViewModel
{
    public int OriginStationId { get; set; }

    public int DestinationStationId { get; set; }

    public List<SelectListItem> Stations { get; set; } = new();

    public RouteResult? Result { get; set; }

    public string? ErrorMessage { get; set; }
}