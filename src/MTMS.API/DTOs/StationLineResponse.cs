
namespace MTMS.API.DTOs;

public class StationLineResponse
{
    public int StationId { get; set; }

    public string StationCode { get; set; } = string.Empty;

    public string StationName { get; set; } = string.Empty;

    public bool IsActive { get; set; }

    public List<MetroLineResponse> MetroLines { get; set; } = [];
}
