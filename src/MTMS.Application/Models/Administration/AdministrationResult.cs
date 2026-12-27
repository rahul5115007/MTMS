namespace MTMS.Application.Models.Administration;

public class AdministrationResult<T>
{
    public bool Succeeded { get; set; }

    public T? Data { get; set; }

    public string? ErrorCode { get; set; }

    public string? ErrorMessage { get; set; }

    public List<string> Errors { get; set; } = new();
}