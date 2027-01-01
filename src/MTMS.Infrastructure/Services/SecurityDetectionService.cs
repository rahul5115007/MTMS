
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using MTMS.Application.Interfaces;
using MTMS.Application.Models.Email;
using MTMS.Domain.Entities;
using MTMS.Infrastructure.Data;
using System.Net;

namespace MTMS.Infrastructure.Services;

public class SecurityDetectionService : ISecurityDetectionService
{
    private readonly MTMSDbContext _context;
    private readonly IEmailService _emailService;
    private readonly ILogger<SecurityDetectionService> _logger;

    public SecurityDetectionService(
        MTMSDbContext context,
        IEmailService emailService,
        ILogger<SecurityDetectionService> logger)
    {
        _context = context;
        _emailService = emailService;
        _logger = logger;
    }

    public async Task DetectSuspiciousActivityAsync(
        UserLoginHistory loginHistory,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(loginHistory);

        if (loginHistory.Id <= 0)
        {
            throw new ArgumentException(
                "Login history must be saved before suspicious activity detection.",
                nameof(loginHistory));
        }

        var events = new List<SecurityEvent>();

        // Rule 1: Five or more failed attempts within 10 minutes.
        if (!loginHistory.IsSuccessful)
        {
            var windowStart = loginHistory.LoginAtUtc.AddMinutes(-10);

            var failedAttempts = await _context.UserLoginHistories
                .CountAsync(
                    history =>
                        history.UserId == loginHistory.UserId &&
                        !history.IsSuccessful &&
                        history.LoginAtUtc >= windowStart &&
                        history.LoginAtUtc <= loginHistory.LoginAtUtc,
                    cancellationToken);

            if (failedAttempts >= 5)
            {
                const string eventType = "RepeatedFailedLogins";

                if (!await HasRecentEventAsync(
                    loginHistory.UserId,
                    eventType,
                    loginHistory.LoginAtUtc,
                    cancellationToken))
                {
                    events.Add(CreateEvent(
                        loginHistory,
                        eventType,
                        $"The account had {failedAttempts} failed login attempts within 10 minutes."));
                }
            }
        }

        // New IP and device detection applies to successful logins.
        if (loginHistory.IsSuccessful)
        {
            var previousSuccessfulLogins = _context.UserLoginHistories
                .AsNoTracking()
                .Where(history =>
                    history.UserId == loginHistory.UserId &&
                    history.IsSuccessful &&
                    history.Id != loginHistory.Id &&
                    history.LoginAtUtc < loginHistory.LoginAtUtc);

            var hasPreviousSuccessfulLogin =
                await previousSuccessfulLogins.AnyAsync(cancellationToken);

            if (hasPreviousSuccessfulLogin)
            {
                // Rule 2: New IP address.
                if (!string.IsNullOrWhiteSpace(loginHistory.IpAddress))
                {
                    var ipPreviouslyUsed = await previousSuccessfulLogins
                        .AnyAsync(
                            history => history.IpAddress == loginHistory.IpAddress,
                            cancellationToken);

                    if (!ipPreviouslyUsed)
                    {
                        events.Add(CreateEvent(
                            loginHistory,
                            "NewIpAddress",
                            $"A successful login occurred from a new IP address: {loginHistory.IpAddress}."));
                    }
                }

                // Rule 3: New browser or operating-system combination.
                if (!string.IsNullOrWhiteSpace(loginHistory.Browser) ||
                    !string.IsNullOrWhiteSpace(loginHistory.OperatingSystem))
                {
                    var devicePreviouslyUsed =
                        await previousSuccessfulLogins.AnyAsync(
                            history =>
                                history.Browser == loginHistory.Browser &&
                                history.OperatingSystem == loginHistory.OperatingSystem,
                            cancellationToken);

                    if (!devicePreviouslyUsed)
                    {
                        events.Add(CreateEvent(
                            loginHistory,
                            "NewDevice",
                            $"A successful login occurred using a new browser or operating system: {loginHistory.Browser ?? "Unknown"} / {loginHistory.OperatingSystem ?? "Unknown"}."));
                    }
                }
            }
        }

        if (events.Count == 0)
            return;

        // Save security events first.
        _context.SecurityEvents.AddRange(events);

        await _context.SaveChangesAsync(cancellationToken);

        // Notify only for suspicious successful logins.
        var shouldNotify = events.Any(securityEvent =>
            securityEvent.EventType == "NewIpAddress" ||
            securityEvent.EventType == "NewDevice");

        if (shouldNotify)
        {
            await SendSecurityNotificationAsync(
                loginHistory,
                events,
                cancellationToken);
        }
    }

    private async Task SendSecurityNotificationAsync(
        UserLoginHistory loginHistory,
        IReadOnlyCollection<SecurityEvent> events,
        CancellationToken cancellationToken)
    {
        try
        {
            var eventDescriptions = string.Join(
                "<br/>",
                events.Select(e => WebUtility.HtmlEncode(e.Description)));

            var emailBody = $"""
                <h2>MTMS Security Alert</h2>

                <p>Hello,</p>

                <p>We detected a successful login to your MTMS account
                from a new IP address or device.</p>

                <h3>Login details</h3>

                <p>
                    <strong>Date and time (UTC):</strong>
                    {WebUtility.HtmlEncode(loginHistory.LoginAtUtc.ToString("yyyy-MM-dd HH:mm:ss"))}
                    <br/>

                    <strong>IP address:</strong>
                    {WebUtility.HtmlEncode(loginHistory.IpAddress ?? "Unknown")}
                    <br/>

                    <strong>Browser:</strong>
                    {WebUtility.HtmlEncode(loginHistory.Browser ?? "Unknown")}
                    <br/>

                    <strong>Operating system:</strong>
                    {WebUtility.HtmlEncode(loginHistory.OperatingSystem ?? "Unknown")}
                    <br/>

                    <strong>Login method:</strong>
                    {WebUtility.HtmlEncode(loginHistory.LoginMethod)}
                </p>

                <h3>Security event</h3>

                <p>{eventDescriptions}</p>

                <p>If this was you, no action is required.</p>

                <p>
                    If you do not recognize this activity, please
                    change your password and review your account security.
                </p>

                <p>MTMS Security Team</p>
                """;

            var message = new EmailMessage
            {
                To = loginHistory.Email,
                Subject = "MTMS Security Alert - New Login Detected",
                HtmlBody = emailBody
            };

            await _emailService.SendEmailAsync(
                message,
                cancellationToken);
        }
        catch (Exception ex)
        {
            // Email failure must not interrupt the authentication flow.
            _logger.LogError(
                ex,
                "Failed to send suspicious login notification for user {UserId}.",
                loginHistory.UserId);
        }
    }

    private async Task<bool> HasRecentEventAsync(
        string userId,
        string eventType,
        DateTime occurredAtUtc,
        CancellationToken cancellationToken)
    {
        var cooldownStart = occurredAtUtc.AddMinutes(-30);

        return await _context.SecurityEvents
            .AnyAsync(
                securityEvent =>
                    securityEvent.UserId == userId &&
                    securityEvent.EventType == eventType &&
                    securityEvent.OccurredAtUtc >= cooldownStart &&
                    securityEvent.OccurredAtUtc <= occurredAtUtc,
                cancellationToken);
    }

    private static SecurityEvent CreateEvent(
        UserLoginHistory loginHistory,
        string eventType,
        string description)
    {
        return new SecurityEvent
        {
            UserId = loginHistory.UserId,
            Email = loginHistory.Email,
            EventType = eventType,
            Description = description,
            IpAddress = loginHistory.IpAddress,
            Browser = loginHistory.Browser,
            OperatingSystem = loginHistory.OperatingSystem,
            OccurredAtUtc = loginHistory.LoginAtUtc,
            IsResolved = false
        };
    }
}
