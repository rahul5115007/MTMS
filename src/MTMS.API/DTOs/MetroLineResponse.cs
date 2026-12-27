namespace MTMS.API.DTOs;

public class MetroLineResponse
{
    public int Id { get; set; }

    public string LineCode { get; set; } = string.Empty;

    public string LineName { get; set; } = string.Empty;

    public bool IsActive { get; set; }
}