
using System.Text;

using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;

using MTMS.API.DTOs;
using MTMS.API.Services;
using MTMS.Application.Interfaces;
using MTMS.Application.Models.Email;
using MTMS.Infrastructure.Identity;

namespace MTMS.API.Controllers;

[ApiController]
[ApiVersion(1.0)]
[Route("api/v{version:apiVersion}/auth")]
public class AuthController : ControllerBase
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IJwtTokenService _jwtTokenService;
    private readonly IRefreshTokenService _refreshTokenService;
    private readonly IEmailService _emailService;
    private readonly IEmailOtpService _emailOtpService;
    private readonly IConfiguration _configuration;

    public AuthController(
        UserManager<ApplicationUser> userManager,
        IJwtTokenService jwtTokenService,
        IRefreshTokenService refreshTokenService,
        IEmailService emailService,
        IEmailOtpService emailOtpService,
        IConfiguration configuration)
    {
        _userManager = userManager;
        _jwtTokenService = jwtTokenService;
        _refreshTokenService = refreshTokenService;
        _emailService = emailService;
        _emailOtpService = emailOtpService;
        _configuration = configuration;
    }

    // REGISTER OPERATOR
    [AllowAnonymous]
    [HttpPost("register")]
    public async Task<IActionResult> Register(
        [FromBody] RegisterRequest request)
    {
        var email = request.Email.Trim();

        var existingUser = await _userManager.FindByEmailAsync(email);

        if (existingUser != null)
        {
            return Accepted(new
            {
                message = "If registration is possible, a confirmation email will be sent. If you already have an account, use the resend-confirmation endpoint."
            });
        }

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FullName = request.FullName.Trim(),
            IsActive = true,
            EmailConfirmed = false
        };

        var createResult = await _userManager.CreateAsync(
            user,
            request.Password);

        if (!createResult.Succeeded)
        {
            return BadRequest(new
            {
                message = "Registration could not be completed.",
                errors = createResult.Errors.Select(e => e.Description)
            });
        }

        var roleResult = await _userManager.AddToRoleAsync(
            user,
            "Operator");

        if (!roleResult.Succeeded)
        {
            await _userManager.DeleteAsync(user);

            return Problem(
                title: "The Operator role could not be assigned.",
                statusCode: StatusCodes.Status500InternalServerError);
        }

        await SendConfirmationEmailAsync(user);

        return Accepted(new
        {
            message = "Registration successful. Please check your email to confirm your account."
        });
    }

    // CONFIRM EMAIL
    [AllowAnonymous]
    [HttpGet("confirm-email")]
    public async Task<IActionResult> ConfirmEmail(
        [FromQuery] string userId,
        [FromQuery] string token)
    {
        if (string.IsNullOrWhiteSpace(userId) ||
            string.IsNullOrWhiteSpace(token))
        {
            return BadRequest(new
            {
                message = "A valid user ID and confirmation token are required."
            });
        }

        var user = await _userManager.FindByIdAsync(userId);

        if (user == null)
        {
            return BadRequest(new
            {
                message = "The confirmation link is invalid or expired."
            });
        }

        if (user.EmailConfirmed)
        {
            return Ok(new
            {
                message = "Email address is already confirmed. You can now log in."
            });
        }

        try
        {
            var decodedToken = Encoding.UTF8.GetString(
                WebEncoders.Base64UrlDecode(token));

            var result = await _userManager.ConfirmEmailAsync(
                user,
                decodedToken);

            if (!result.Succeeded)
            {
                return BadRequest(new
                {
                    message = "The confirmation link is invalid or expired."
                });
            }

            return Ok(new
            {
                message = "Email confirmed successfully. You can now log in."
            });
        }
        catch (FormatException)
        {
            return BadRequest(new
            {
                message = "The confirmation link is invalid or expired."
            });
        }
    }

    // RESEND CONFIRMATION EMAIL
    [AllowAnonymous]
    [HttpPost("resend-confirmation")]
    public async Task<IActionResult> ResendConfirmation(
        [FromBody] ResendConfirmationRequest request)
    {
        var genericMessage =
            "If an unconfirmed account exists for this email, a confirmation email will be sent.";

        var user = await _userManager.FindByEmailAsync(
            request.Email.Trim());

        if (user == null ||
            user.EmailConfirmed ||
            !user.IsActive)
        {
            return Accepted(new { message = genericMessage });
        }

        await SendConfirmationEmailAsync(user);

        return Accepted(new { message = genericMessage });
    }

    // PASSWORD LOGIN
    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<IActionResult> Login(
        [FromBody] LoginRequest request)
    {
        var user = await _userManager.FindByEmailAsync(
            request.Email.Trim());

        if (user == null || !user.IsActive)
        {
            return Unauthorized(new
            {
                message = "Invalid email or password."
            });
        }

        if (await _userManager.IsLockedOutAsync(user))
        {
            return Unauthorized(new
            {
                message = "Account is temporarily locked."
            });
        }

        var passwordValid =
            await _userManager.CheckPasswordAsync(
                user,
                request.Password);

        if (!passwordValid)
        {
            await _userManager.AccessFailedAsync(user);

            return Unauthorized(new
            {
                message = "Invalid email or password."
            });
        }

        await _userManager.ResetAccessFailedCountAsync(user);

        if (!user.EmailConfirmed)
        {
            return StatusCode(
                StatusCodes.Status403Forbidden,
                new
                {
                    message = "Please confirm your email address before logging in."
                });
        }

        return Ok(await CreateLoginResponseAsync(user));
    }

    // REQUEST EMAIL OTP
    [AllowAnonymous]
    [HttpPost("request-otp")]
    public async Task<IActionResult> RequestEmailOtp(
        [FromBody] RequestEmailOtpRequest request,
        CancellationToken cancellationToken)
    {
        await _emailOtpService.RequestOtpAsync(
            request.Email,
            cancellationToken);

        return Accepted(new
        {
            message = "If an eligible account exists for this email, a verification code will be sent."
        });
    }

    // VERIFY EMAIL OTP AND LOGIN
    [AllowAnonymous]
    [HttpPost("verify-otp")]
    public async Task<IActionResult> VerifyEmailOtp(
        [FromBody] VerifyEmailOtpRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _emailOtpService.VerifyOtpAsync(
            request.Email,
            request.Otp,
            cancellationToken);

        if (result != EmailOtpVerificationResult.Success)
        {
            return Unauthorized(new
            {
                message = "The verification code is invalid, expired or unavailable. Please request a new code."
            });
        }

        var user = await _userManager.FindByEmailAsync(
            request.Email.Trim());

        if (user == null ||
            !user.IsActive ||
            !user.EmailConfirmed)
        {
            return Unauthorized(new
            {
                message = "The verification code is invalid, expired or unavailable. Please request a new code."
            });
        }

        return Ok(await CreateLoginResponseAsync(user));
    }

    // REFRESH ACCESS TOKEN
    [AllowAnonymous]
    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh(
        [FromBody] RefreshRequest request)
    {
        var result = await _refreshTokenService.RotateAsync(
            request.RefreshToken);

        if (result.Status != RefreshTokenStatus.Success ||
            result.UserId == null ||
            result.NewToken == null)
        {
            return Unauthorized(new
            {
                message = "Refresh token is invalid, expired or revoked. Please log in again."
            });
        }

        var user = await _userManager.FindByIdAsync(
            result.UserId);

        if (user == null ||
            !user.IsActive ||
            !user.EmailConfirmed)
        {
            return Unauthorized(new
            {
                message = "Account is unavailable. Please log in again."
            });
        }

        var (accessToken, accessExpiresAt) =
            await _jwtTokenService.CreateAccessTokenAsync(user);

        var response = new RefreshResponse
        {
            AccessToken = accessToken,
            ExpiresAt = accessExpiresAt,

            RefreshToken = result.NewToken.Token,
            RefreshTokenExpiresAt =
                result.NewToken.ExpiresAtUtc
        };

        return Ok(response);
    }

    // LOGOUT
    [AllowAnonymous]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout(
        [FromBody] LogoutRequest request)
    {
        await _refreshTokenService.RevokeAsync(
            request.RefreshToken);

        return NoContent();
    }

    // CREATE ACCESS TOKEN AND REFRESH TOKEN
    private async Task<LoginResponse> CreateLoginResponseAsync(
        ApplicationUser user)
    {
        var (accessToken, accessExpiresAt) =
            await _jwtTokenService.CreateAccessTokenAsync(user);

        var refreshToken =
            await _refreshTokenService.CreateAsync(user.Id);

        var roles = await _userManager.GetRolesAsync(user);

        return new LoginResponse
        {
            AccessToken = accessToken,
            ExpiresAt = accessExpiresAt,

            RefreshToken = refreshToken.Token,
            RefreshTokenExpiresAt = refreshToken.ExpiresAtUtc,

            UserId = user.Id,
            Email = user.Email ?? string.Empty,
            FullName = user.FullName,
            Roles = roles
        };
    }

    // SEND EMAIL CONFIRMATION
    private async Task SendConfirmationEmailAsync(
        ApplicationUser user)
    {
        var token = await _userManager.GenerateEmailConfirmationTokenAsync(
            user);

        var encodedToken = WebEncoders.Base64UrlEncode(
            Encoding.UTF8.GetBytes(token));

        var baseUrl = _configuration[
            "ApiSettings:PublicBaseUrl"]?.TrimEnd('/');

        if (string.IsNullOrWhiteSpace(baseUrl))
        {
            throw new InvalidOperationException(
                "ApiSettings:PublicBaseUrl is not configured.");
        }

        var confirmationUrl =
            $"{baseUrl}/api/v1/auth/confirm-email" +
            $"?userId={Uri.EscapeDataString(user.Id)}" +
            $"&token={Uri.EscapeDataString(encodedToken)}";

        var message = new EmailMessage
        {
            To = user.Email!,
            Subject = "Confirm your MTMS email address",
            HtmlBody = $"""
                <h2>Welcome to MTMS</h2>
                <p>Hello {System.Net.WebUtility.HtmlEncode(user.FullName)},</p>
                <p>Please confirm your email address by clicking the link below:</p>
                <p>
                    <a href="{confirmationUrl}">
                        Confirm My Email
                    </a>
                </p>
                <p>If you did not create this account, you can ignore this email.</p>
                """
        };

        await _emailService.SendEmailAsync(message);
    }
}
