
using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using MTMS.Application.Interfaces;
using MTMS.Application.Models.Email;
using MTMS.Infrastructure.Configuration;

namespace MTMS.API.Controllers;

[ApiController]
[ApiVersion(1.0)]
[Route("api/v{version:apiVersion}/email")]
[Authorize(Roles = "Admin")]
public class EmailTestController : ControllerBase
{
    private readonly IEmailService _emailService;
    private readonly EmailSettings _settings;
    private readonly IHostEnvironment _environment;

    public EmailTestController(
        IEmailService emailService,
        IOptions<EmailSettings> settings,
        IHostEnvironment environment)
    {
        _emailService = emailService;
        _settings = settings.Value;
        _environment = environment;
    }

    [HttpPost("test")]
    public async Task<IActionResult> SendTestEmail(
        CancellationToken cancellationToken)
    {
        if (!_environment.IsDevelopment())
        {
            return NotFound();
        }

        if (string.IsNullOrWhiteSpace(_settings.FromEmail))
        {
            return Problem(
                title: "Email configuration is incomplete.",
                statusCode: StatusCodes.Status500InternalServerError);
        }

        var message = new EmailMessage
        {
            To = _settings.FromEmail,
            Subject = "MTMS Email Configuration Test",
            HtmlBody = """
                <h2>MTMS Email Test Successful</h2>
                <p>Your MTMS application successfully sent this email.</p>
                <p>Gmail SMTP configuration is working.</p>
                """
        };

        await _emailService.SendEmailAsync(
            message,
            cancellationToken);

        return Ok(new
        {
            message = "Test email sent successfully."
        });
    }
}
