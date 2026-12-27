namespace MTMS.API.DTOs;

public class StationResponse
{
    public int Id { get; set; }

    public string StationCode { get; set; } = string.Empty;

    public string StationName { get; set; } = string.Empty;

    public bool IsActive { get; set; }
}