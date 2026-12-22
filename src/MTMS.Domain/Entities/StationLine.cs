namespace MTMS.Domain.Entities;

public class StationLine
{
    public int StationId { get; set; }

    public Station Station { get; set; } = null!;

    public int MetroLineId { get; set; }

    public MetroLine MetroLine { get; set; } = null!;
}