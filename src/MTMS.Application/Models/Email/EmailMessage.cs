namespace MTMS.Application.Models.Email;

public class EmailMessage
{
    public required string To { get; set; }

    public required string Subject { get; set; }

    public required string HtmlBody { get; set; }
}