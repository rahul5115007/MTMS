
using System.Security.Claims;
using System.Text;
using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.AspNetCore.RateLimiting;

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
    private readonly IUserSessionService _userSessionService;
    private readonly IEmailService _emailService;
    private readonly IEmailOtpService _emailOtpService;
    private readonly IConfiguration _configuration;

    private readonly IAuthenticatorSecretStore _authenticatorSecretStore;
    private readonly IAuthenticatorService _authenticatorService;
    private readonly IMfaRecoveryCodeService _mfaRecoveryCodeService;
    private readonly IMfaLoginChallengeService _mfaLoginChallengeService;

    public AuthController(
        UserManager<ApplicationUser> userManager,
        IJwtTokenService jwtTokenService,
        IRefreshTokenService refreshTokenService,
        IUserSessionService userSessionService,
        IEmailService emailService,
        IEmailOtpService emailOtpService,
        IConfiguration configuration,
        IMfaLoginChallengeService mfaLoginChallengeService,
        IAuthenticatorSecretStore authenticatorSecretStore,
        IAuthenticatorService authenticatorService,
        IMfaRecoveryCodeService mfaRecoveryCodeService,
        ITotpReplayProtectionService totpReplayProtectionService)
    {
        _userManager = userManager;
        _jwtTokenService = jwtTokenService;
        _refreshTokenService = refreshTokenService;
        _userSessionService = userSessionService;
        _emailService = emailService;
        _emailOtpService = emailOtpService;
        _configuration = configuration;

        _mfaLoginChallengeService = mfaLoginChallengeService;
        _authenticatorSecretStore = authenticatorSecretStore;
        _authenticatorService = authenticatorService;
        _mfaRecoveryCodeService = mfaRecoveryCodeService;
    }

    // REGISTER OPERATOR
    [AllowAnonymous]
    [EnableRateLimiting("Register")]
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
    [HttpPost("confirm-email")]
    public async Task<IActionResult> ConfirmEmail(
        [FromBody] ConfirmEmailRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.UserId) ||
            string.IsNullOrWhiteSpace(request.Token))
        {
            return BadRequest(new
            {
                message = "A valid user ID and confirmation token are required."
            });
        }

        var user = await _userManager.FindByIdAsync(request.UserId);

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
                WebEncoders.Base64UrlDecode(request.Token));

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
    [EnableRateLimiting("ResendConfirmation")]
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

    // FORGOT PASSWORD
    [AllowAnonymous]
    [EnableRateLimiting("ForgotPassword")]
    [HttpPost("forgot-password")]
    public async Task<IActionResult> ForgotPassword(
        [FromBody] ForgotPasswordRequest request)
    {
        var genericMessage =
            "If an eligible account exists for this email, a password reset link will be sent.";

        var user = await _userManager.FindByEmailAsync(
            request.Email.Trim());

        if (user == null ||
            !user.IsActive ||
            !user.EmailConfirmed)
        {
            return Accepted(new { message = genericMessage });
        }

        await SendPasswordResetEmailAsync(user);

        return Accepted(new { message = genericMessage });
    }

    // RESET PASSWORD
    [AllowAnonymous]
    [EnableRateLimiting("ResetPassword")]
    [HttpPost("reset-password")]
    public async Task<IActionResult> ResetPassword(
        [FromBody] ResetPasswordRequest request)
    {
        var user = await _userManager.FindByEmailAsync(
            request.Email.Trim());

        if (user == null ||
            !user.IsActive ||
            !user.EmailConfirmed)
        {
            return BadRequest(new
            {
                message = "The password reset link is invalid or expired, or the password does not meet the requirements."
            });
        }

        try
        {
            var decodedToken = Encoding.UTF8.GetString(
                WebEncoders.Base64UrlDecode(request.Token));

            var result = await _userManager.ResetPasswordAsync(
                user,
                decodedToken,
                request.NewPassword);

            if (!result.Succeeded)
            {
                return BadRequest(new
                {
                    message = "The password reset link is invalid or expired, or the password does not meet the requirements."
                });
            }

            // Revoke all existing MVC and API sessions.
            await _userSessionService.RevokeAllSessionsAsync(
                user.Id);

            return Ok(new
            {
                message = "Your password has been reset successfully. All existing sessions have been revoked. Please log in again."
            });
        }
        catch (FormatException)
        {
            return BadRequest(new
            {
                message = "The password reset link is invalid or expired."
            });
        }
    }
    // PASSWORD LOGIN
    [AllowAnonymous]
    [EnableRateLimiting("Login")]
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

        return await CreatePrimaryAuthenticationResponseAsync(
            user,
            "Password");
    }

    // REQUEST EMAIL OTP
    [AllowAnonymous]
    [EnableRateLimiting("RequestEmailOtp")]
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
    [EnableRateLimiting("VerifyEmailOtp")]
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

        return await CreatePrimaryAuthenticationResponseAsync(
            user,
            "Email OTP");
    }

    // VERIFY MFA LOGIN
    [AllowAnonymous]
    [EnableRateLimiting("VerifyMfa")]
    [HttpPost("verify-mfa")]
    public async Task<IActionResult> VerifyMfaLogin(
        [FromBody] VerifyMfaLoginRequest request,
        CancellationToken cancellationToken)
    {
        var challengeToken = request.ChallengeToken;
        var code = request.Code?.Trim();

        if (string.IsNullOrWhiteSpace(challengeToken) ||
            string.IsNullOrWhiteSpace(code))
        {
            return BadRequest(new
            {
                message = "A challenge token and verification code are required."
            });
        }

        var userId = await _mfaLoginChallengeService.FindUserIdAsync(
            challengeToken,
            cancellationToken);

        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized(new
            {
                message = "The MFA challenge is invalid or expired."
            });
        }

        var user = await _userManager.FindByIdAsync(userId);

        if (user == null ||
            !user.IsActive ||
            !user.EmailConfirmed ||
            !user.TwoFactorEnabled)
        {
            return Unauthorized(new
            {
                message = "The MFA challenge is invalid or expired."
            });
        }

        var challengeValid =
            await _mfaLoginChallengeService.IsValidAsync(
                user.Id,
                challengeToken,
                cancellationToken);

        if (!challengeValid)
        {
            return Unauthorized(new
            {
                message = "The MFA challenge is invalid or expired."
            });
        }

        var verified = false;
        var totpMatched = false;
        var challengeConsumed = false;

        // STEP 1: Verify authenticator-app TOTP.
        if (code.Length == 6 && code.All(char.IsAsciiDigit))
        {
            var secret = await _authenticatorSecretStore.GetAsync(
                user.Id,
                cancellationToken);

            if (!string.IsNullOrWhiteSpace(secret))
            {
                var matchingTimeStep =
                    _authenticatorService.GetMatchingTimeStep(
                        secret,
                        code);

                if (matchingTimeStep.HasValue)
                {
                    totpMatched = true;

                    verified =
                        await _mfaLoginChallengeService.TryAcceptTotpAndConsumeAsync(
                            user.Id,
                            challengeToken,
                            matchingTimeStep.Value,
                            cancellationToken);

                    challengeConsumed = verified;
                }
            }
        }

        // STEP 2: Verify recovery code.
        if (!totpMatched)
        {
            challengeConsumed =
                await _mfaRecoveryCodeService
                    .RedeemAndConsumeChallengeAsync(
                        user.Id,
                        code,
                        challengeToken,
                        cancellationToken);

            verified = challengeConsumed;
        }

        if (!verified || !challengeConsumed)
        {
            await _mfaLoginChallengeService.RecordFailedAttemptAsync(
                user.Id,
                challengeToken,
                cancellationToken);

            return Unauthorized(new
            {
                message = "The verification code is invalid."
            });
        }

        return Ok(await CreateLoginResponseAsync(
            user,
            "Authenticator MFA"));
    }

    // REFRESH ACCESS TOKEN
    [AllowAnonymous]
    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh(
        [FromBody] RefreshRequest request)
    {
        var familyId = await _refreshTokenService.GetFamilyIdAsync(
            request.RefreshToken);

        if (!familyId.HasValue)
        {
            return Unauthorized(new
            {
                message = "Refresh token is invalid, expired or revoked. Please log in again."
            });
        }

        var session = await _userSessionService
            .GetActiveSessionByFamilyIdAsync(familyId.Value);

        if (session == null)
        {
            await _refreshTokenService.RevokeAsync(
                request.RefreshToken);

            return Unauthorized(new
            {
                message = "Session has expired or been revoked. Please log in again."
            });
        }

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
            await _jwtTokenService.CreateAccessTokenAsync(
                user,
                session.Id);

        var response = new RefreshResponse
        {
            AccessToken = accessToken,
            ExpiresAt = accessExpiresAt,
            RefreshToken = result.NewToken.Token,
            RefreshTokenExpiresAt = result.NewToken.ExpiresAtUtc
        };

        return Ok(response);
    }

    // LOGOUT
    [AllowAnonymous]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout(
        [FromBody] LogoutRequest request)
    {
        var familyId = await _refreshTokenService.GetFamilyIdAsync(
            request.RefreshToken);

        if (familyId.HasValue)
        {
            var session = await _userSessionService
                .GetActiveSessionByFamilyIdAsync(familyId.Value);

            if (session != null)
            {
                await _userSessionService.RevokeSessionAsync(
                    session.Id,
                    session.UserId);
            }
        }

        await _refreshTokenService.RevokeAsync(
            request.RefreshToken);

        return NoContent();
    }

    // HANDLE PRIMARY AUTHENTICATION AND MFA REQUIREMENT
    private async Task<IActionResult> CreatePrimaryAuthenticationResponseAsync(
        ApplicationUser user,
        string loginMethod)
    {
        if (user.TwoFactorEnabled)
        {
            var challenge = await _mfaLoginChallengeService.CreateAsync(
                user.Id,
                HttpContext.RequestAborted);

            return Accepted(new MfaLoginChallengeResponse
            {
                MfaRequired = true,
                ChallengeToken = challenge.Token,
                ExpiresAtUtc = challenge.ExpiresAtUtc
            });
        }

        return Ok(await CreateLoginResponseAsync(
            user,
            loginMethod));
    }

    // CREATE ACCESS TOKEN, REFRESH TOKEN AND API SESSION
    private async Task<LoginResponse> CreateLoginResponseAsync(
        ApplicationUser user,
        string loginMethod)
    {
        var refreshToken =
            await _refreshTokenService.CreateAsync(user.Id);

        var session = await _userSessionService.CreateSessionAsync(
            userId: user.Id,
            familyId: refreshToken.FamilyId,
            authenticationType: "API",
            loginMethod: loginMethod,
            expiresAtUtc: refreshToken.ExpiresAtUtc,
            ipAddress: HttpContext.Connection.RemoteIpAddress?.ToString(),
            browser: Request.Headers.UserAgent.ToString(),
            operatingSystem: null,
            cancellationToken: HttpContext.RequestAborted);

        var (accessToken, accessExpiresAt) =
            await _jwtTokenService.CreateAccessTokenAsync(
                user,
                session.Id);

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

        var confirmationBaseUrl = _configuration[
            "WebSettings:EmailConfirmationUrl"]?.TrimEnd('/');

        if (string.IsNullOrWhiteSpace(confirmationBaseUrl))
        {
            throw new InvalidOperationException(
                "WebSettings:EmailConfirmationUrl is not configured.");
        }

        var confirmationUrl =
            $"{confirmationBaseUrl}" +
            $"?userId={Uri.EscapeDataString(user.Id)}" +
            $"&token={Uri.EscapeDataString(encodedToken)}";

        var message = new EmailMessage
        {
            To = user.Email!,
            Subject = "Confirm your MTMS email address",
            HtmlBody = $"""
            <h2>Welcome to MTMS</h2>
            <p>Hello {System.Net.WebUtility.HtmlEncode(user.FullName)},</p>
            <p>Please confirm your email address by clicking the button below:</p>
            <p><a href="{confirmationUrl}">Confirm My Email</a></p>
            <p>If you did not create this account, you can ignore this email.</p>
            """
        };

        await _emailService.SendEmailAsync(message);
    }

    // SEND PASSWORD RESET EMAIL
    private async Task SendPasswordResetEmailAsync(
        ApplicationUser user)
    {
        var token = await _userManager.GeneratePasswordResetTokenAsync(
            user);

        var encodedToken = WebEncoders.Base64UrlEncode(
            Encoding.UTF8.GetBytes(token));

        var resetPageUrl = _configuration[
            "WebSettings:PasswordResetUrl"];

        if (string.IsNullOrWhiteSpace(resetPageUrl))
        {
            throw new InvalidOperationException(
                "WebSettings:PasswordResetUrl is not configured.");
        }

        var separator = resetPageUrl.Contains('?') ? '&' : '?';

        var resetUrl =
            $"{resetPageUrl}{separator}" +
            $"email={Uri.EscapeDataString(user.Email!)}" +
            $"&token={Uri.EscapeDataString(encodedToken)}";

        var safeResetUrl =
            System.Net.WebUtility.HtmlEncode(resetUrl);

        var safeName =
            System.Net.WebUtility.HtmlEncode(user.FullName);

        var message = new EmailMessage
        {
            To = user.Email!,
            Subject = "Reset your MTMS password",
            HtmlBody = $"""
                <h2>MTMS Password Reset</h2>
                <p>Hello {safeName},</p>
                <p>We received a request to reset your MTMS account password.</p>
                <p><a href="{safeResetUrl}">Reset My Password</a></p>
                <p>This link is time-limited and can only be used with a valid reset token.</p>
                <p>If you did not request a password reset, you can safely ignore this email.</p>
                """
        };

        await _emailService.SendEmailAsync(message);
    }
}
