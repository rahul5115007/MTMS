
using Microsoft.AspNetCore.Mvc.Rendering;
using MTMS.Domain.Entities;

namespace MTMS.Web.ViewModels;

public class TokenIssuanceViewModel
{
    public int OriginStationId { get; set; }

    public int DestinationStationId { get; set; }

    public DateTime JourneyDate { get; set; } = DateTime.Today;

    public string FareProduct { get; set; } = "Standard";

    public List<SelectListItem> Stations { get; set; } = new();

    public List<SelectListItem> FareProducts { get; set; } = new()
    {
        new SelectListItem("Standard", "Standard"),
        new SelectListItem("Airport Express", "Airport Express")
    };

    public TokenTransaction? IssuedToken { get; set; }

    public string? ErrorMessage { get; set; }
}
