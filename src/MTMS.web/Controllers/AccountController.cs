
using System.Security.Claims;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

using MTMS.Application.Interfaces;
using MTMS.Infrastructure.Identity;
using MTMS.Web.ViewModels;

namespace MTMS.Web.Controllers;

public class AccountController : Controller
{
    private const string SessionIdClaimType = "mtms_session_id";

    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly IMfaLoginChallengeService _mfaLoginChallengeService;
    private readonly IAuthenticatorSecretStore _authenticatorSecretStore;
    private readonly IAuthenticatorService _authenticatorService;
    private readonly IMfaRecoveryCodeService _mfaRecoveryCodeService;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IUserLoginHistoryService _userLoginHistoryService;
    private readonly ISecurityDetectionService _securityDetectionService;
    private readonly IUserSessionService _userSessionService;

    public AccountController(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        IMfaLoginChallengeService mfaLoginChallengeService,
        IAuthenticatorSecretStore authenticatorSecretStore,
        IAuthenticatorService authenticatorService,
        IMfaRecoveryCodeService mfaRecoveryCodeService,
        IHttpClientFactory httpClientFactory,
        IUserLoginHistoryService userLoginHistoryService,
        ISecurityDetectionService securityDetectionService,
        IUserSessionService userSessionService)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _mfaLoginChallengeService = mfaLoginChallengeService;
        _authenticatorSecretStore = authenticatorSecretStore;
        _authenticatorService = authenticatorService;
        _mfaRecoveryCodeService = mfaRecoveryCodeService;
        _httpClientFactory = httpClientFactory;
        _userLoginHistoryService = userLoginHistoryService;
        _securityDetectionService = securityDetectionService;
        _userSessionService = userSessionService;
    }

    // ==========================================
    // LOGIN
    // ==========================================

    [AllowAnonymous]
    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Home");

        ViewData["ReturnUrl"] = returnUrl;
        return View(new LoginViewModel());
    }

    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(
        LoginViewModel model,
        string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Home");

        ViewData["ReturnUrl"] = returnUrl;

        if (!ModelState.IsValid)
        {
            model.Password = string.Empty;
            return View(model);
        }

        model.Email = model.Email.Trim();

        var user = await _userManager.FindByEmailAsync(model.Email);

        if (user == null)
        {
            ModelState.AddModelError(
                string.Empty,
                "Invalid email or password.");

            model.Password = string.Empty;
            return View(model);
        }

        if (!user.IsActive || !user.EmailConfirmed)
        {
            await RecordLoginHistoryAsync(
                user,
                "Password",
                false,
                "Inactive account or unverified email");

            ModelState.AddModelError(
                string.Empty,
                "Invalid email or password.");

            model.Password = string.Empty;
            return View(model);
        }

        var result = await _signInManager.PasswordSignInAsync(
            user,
            model.Password,
            model.RememberMe,
            lockoutOnFailure: true);

        if (result.Succeeded)
        {
            await CreateMvcSessionAsync(
                user,
                "Password",
                model.RememberMe);

            await RecordLoginHistoryAsync(
                user,
                "Password",
                true);

            return RedirectToLocal(returnUrl);
        }

        await RecordLoginHistoryAsync(
            user,
            "Password",
            false,
            result.IsLockedOut ? "Account locked" : "Invalid credentials");

        if (result.IsLockedOut)
        {
            ModelState.AddModelError(
                string.Empty,
                "Account temporarily locked. Try again later.");
        }
        else
        {
            ModelState.AddModelError(
                string.Empty,
                "Invalid email or password.");
        }

        model.Password = string.Empty;
        return View(model);
    }

    // ==========================================
    // GOOGLE SIGN-IN
    // ==========================================

    [AllowAnonymous]
    [HttpGet]
    public IActionResult GoogleLogin(string? returnUrl = null)
    {
        var safeReturnUrl = GetSafeReturnUrl(returnUrl);

        var callbackUrl = Url.Action(
            nameof(GoogleResponse),
            "Account",
            new { returnUrl = safeReturnUrl });

        var properties =
            _signInManager.ConfigureExternalAuthenticationProperties(
                GoogleDefaults.AuthenticationScheme,
                callbackUrl!);

        return Challenge(
            properties,
            GoogleDefaults.AuthenticationScheme);
    }

    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> GoogleResponse(
        string? returnUrl = null,
        string? remoteError = null)
    {
        if (!string.IsNullOrWhiteSpace(remoteError))
        {
            TempData["ErrorMessage"] =
                "Google authentication was cancelled or unsuccessful.";

            return RedirectToAction(nameof(Login));
        }

        var info = await _signInManager.GetExternalLoginInfoAsync();

        if (info == null)
        {
            TempData["ErrorMessage"] =
                "Unable to retrieve Google account information.";

            return RedirectToAction(nameof(Login));
        }

        var safeReturnUrl = GetSafeReturnUrl(returnUrl);

        var user = await _userManager.FindByLoginAsync(
            info.LoginProvider,
            info.ProviderKey);

        if (user != null)
        {
            if (!user.IsActive || !user.EmailConfirmed)
            {
                TempData["ErrorMessage"] =
                    "This MTMS account is inactive or its email is unverified.";

                return RedirectToAction(nameof(Login));
            }

            return await CompleteGoogleSignInAsync(
                info,
                safeReturnUrl);
        }

        var verifiedEmail =
            info.Principal.FindFirstValue("urn:google:verified_email");

        var emailVerified =
            info.Principal.FindFirstValue("urn:google:email_verified");

        var isVerified =
            (bool.TryParse(verifiedEmail, out var verified) && verified) ||
            (bool.TryParse(emailVerified, out var emailIsVerified) &&
             emailIsVerified);

        if (!isVerified)
        {
            TempData["ErrorMessage"] =
                "Google did not provide a verified email address.";

            return RedirectToAction(nameof(Login));
        }

        var email =
            info.Principal.FindFirstValue(ClaimTypes.Email) ??
            info.Principal.FindFirstValue("email");

        if (string.IsNullOrWhiteSpace(email))
        {
            TempData["ErrorMessage"] =
                "Google did not provide an email address.";

            return RedirectToAction(nameof(Login));
        }

        email = email.Trim();

        user = await _userManager.FindByEmailAsync(email);

        if (user != null)
        {
            if (!user.IsActive || !user.EmailConfirmed)
            {
                TempData["ErrorMessage"] =
                    "This MTMS account cannot be linked. Please contact an administrator.";

                return RedirectToAction(nameof(Login));
            }

            var linkResult =
                await _userManager.AddLoginAsync(user, info);

            if (!linkResult.Succeeded)
            {
                TempData["ErrorMessage"] =
                    "Unable to link your Google account.";

                return RedirectToAction(nameof(Login));
            }

            return await CompleteGoogleSignInAsync(
                info,
                safeReturnUrl);
        }

        var fullName =
            info.Principal.FindFirstValue(ClaimTypes.Name) ??
            info.Principal.FindFirstValue("name") ??
            email.Split('@')[0];

        user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FullName = fullName,
            EmailConfirmed = true,
            IsActive = true
        };

        var createResult = await _userManager.CreateAsync(user);

        if (!createResult.Succeeded)
        {
            TempData["ErrorMessage"] =
                "Unable to create your MTMS account.";

            return RedirectToAction(nameof(Login));
        }

        var roleResult =
            await _userManager.AddToRoleAsync(user, "Operator");

        if (!roleResult.Succeeded)
        {
            await _userManager.DeleteAsync(user);

            TempData["ErrorMessage"] =
                "Unable to assign the default MTMS role.";

            return RedirectToAction(nameof(Login));
        }

        var addLoginResult =
            await _userManager.AddLoginAsync(user, info);

        if (!addLoginResult.Succeeded)
        {
            await _userManager.DeleteAsync(user);

            TempData["ErrorMessage"] =
                "Unable to link your Google account.";

            return RedirectToAction(nameof(Login));
        }

        return await CompleteGoogleSignInAsync(
            info,
            safeReturnUrl);
    }

    // ==========================================
    // COMPLETE GOOGLE SIGN-IN
    // ==========================================

    private async Task<IActionResult> CompleteGoogleSignInAsync(
        ExternalLoginInfo info,
        string returnUrl)
    {
        var result =
            await _signInManager.ExternalLoginSignInAsync(
                info.LoginProvider,
                info.ProviderKey,
                isPersistent: false,
                bypassTwoFactor: false);

        if (result.Succeeded)
        {
            var user = await _userManager.FindByLoginAsync(
                info.LoginProvider,
                info.ProviderKey);

            if (user != null)
            {
                await CreateMvcSessionAsync(
                    user,
                    "Google",
                    isPersistent: false);

                await RecordLoginHistoryAsync(
                    user,
                    "Google",
                    true);
            }

            return LocalRedirect(returnUrl);
        }

        if (result.IsLockedOut)
        {
            TempData["ErrorMessage"] =
                "Your account is temporarily locked.";

            return RedirectToAction(nameof(Login));
        }

        if (result.RequiresTwoFactor)
        {
            var user = await _userManager.FindByLoginAsync(
                info.LoginProvider,
                info.ProviderKey);

            if (user == null ||
                !user.IsActive ||
                !user.EmailConfirmed ||
                !user.TwoFactorEnabled)
            {
                TempData["ErrorMessage"] =
                    "MFA verification could not be started.";

                return RedirectToAction(nameof(Login));
            }

            var challenge =
                await _mfaLoginChallengeService.CreateAsync(
                    user.Id,
                    HttpContext.RequestAborted);

            TempData["MfaChallengeToken"] = challenge.Token;
            TempData["MfaReturnUrl"] = returnUrl;

            await HttpContext.SignOutAsync(
                IdentityConstants.TwoFactorUserIdScheme);

            return RedirectToAction(nameof(VerifyMfa));
        }

        TempData["ErrorMessage"] =
            "Google sign-in could not be completed.";

        return RedirectToAction(nameof(Login));
    }

    // ==========================================
    // MFA VERIFICATION
    // ==========================================

    [AllowAnonymous]
    [HttpGet]
    public IActionResult VerifyMfa()
    {
        var challengeToken =
            TempData["MfaChallengeToken"] as string;

        var returnUrl =
            TempData["MfaReturnUrl"] as string;

        if (string.IsNullOrWhiteSpace(challengeToken))
        {
            TempData["ErrorMessage"] =
                "Your MFA session is unavailable. Please sign in again.";

            return RedirectToAction(nameof(Login));
        }

        ViewBag.ChallengeToken = challengeToken;
        ViewBag.ReturnUrl = GetSafeReturnUrl(returnUrl);

        return View();
    }

    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> VerifyMfa(
        string? challengeToken,
        string? code,
        string? returnUrl)
    {
        returnUrl = GetSafeReturnUrl(returnUrl);
        code = code?.Trim();

        if (string.IsNullOrWhiteSpace(challengeToken) ||
            string.IsNullOrWhiteSpace(code))
        {
            ModelState.AddModelError(
                string.Empty,
                "A verification code is required.");

            ViewBag.ChallengeToken = challengeToken;
            ViewBag.ReturnUrl = returnUrl;

            return View();
        }

        var cancellationToken = HttpContext.RequestAborted;

        var userId =
            await _mfaLoginChallengeService.FindUserIdAsync(
                challengeToken,
                cancellationToken);

        if (string.IsNullOrWhiteSpace(userId))
        {
            TempData["ErrorMessage"] =
                "Your MFA challenge has expired or is no longer valid. Please sign in again.";

            return RedirectToAction(nameof(Login));
        }

        var user = await _userManager.FindByIdAsync(userId);

        if (user == null ||
            !user.IsActive ||
            !user.EmailConfirmed ||
            !user.TwoFactorEnabled ||
            await _userManager.IsLockedOutAsync(user))
        {
            TempData["ErrorMessage"] =
                "Your account is unavailable. Please sign in again.";

            return RedirectToAction(nameof(Login));
        }

        var challengeValid =
            await _mfaLoginChallengeService.IsValidAsync(
                user.Id,
                challengeToken,
                cancellationToken);

        if (!challengeValid)
        {
            TempData["ErrorMessage"] =
                "Your MFA challenge has expired or is no longer valid.";

            return RedirectToAction(nameof(Login));
        }

        var verified = false;
        var totpMatched = false;

        if (code.Length == 6 && code.All(char.IsAsciiDigit))
        {
            var secret =
                await _authenticatorSecretStore.GetAsync(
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
                        await _mfaLoginChallengeService
                            .TryAcceptTotpAndConsumeAsync(
                                user.Id,
                                challengeToken,
                                matchingTimeStep.Value,
                                cancellationToken);
                }
            }
        }

        if (!totpMatched)
        {
            verified =
                await _mfaRecoveryCodeService
                    .RedeemAndConsumeChallengeAsync(
                        user.Id,
                        code,
                        challengeToken,
                        cancellationToken);
        }

        if (!verified)
        {
            await _mfaLoginChallengeService.RecordFailedAttemptAsync(
                user.Id,
                challengeToken,
                cancellationToken);

            var stillValid =
                await _mfaLoginChallengeService.IsValidAsync(
                    user.Id,
                    challengeToken,
                    cancellationToken);

            if (!stillValid)
            {
                TempData["ErrorMessage"] =
                    "The MFA challenge is no longer valid. Please sign in again.";

                return RedirectToAction(nameof(Login));
            }

            ModelState.AddModelError(
                string.Empty,
                "The verification code is invalid.");

            ViewBag.ChallengeToken = challengeToken;
            ViewBag.ReturnUrl = returnUrl;

            return View();
        }

        await CreateMvcSessionAsync(
            user,
            "Google + MFA",
            isPersistent: false);

        await RecordLoginHistoryAsync(
            user,
            "Google + MFA",
            true);

        return LocalRedirect(returnUrl);
    }

    // ==========================================
    // FORGOT PASSWORD
    // ==========================================

    [AllowAnonymous]
    [HttpGet]
    public IActionResult ForgotPassword()
    {
        return View(new ForgotPasswordViewModel());
    }

    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ForgotPassword(
        ForgotPasswordViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        try
        {
            var client = _httpClientFactory.CreateClient("MTMSApi");

            var response = await client.PostAsJsonAsync(
                "api/v1/auth/forgot-password",
                new
                {
                    email = model.Email.Trim()
                });

            if (response.IsSuccessStatusCode)
            {
                return RedirectToAction(
                    nameof(ForgotPasswordConfirmation));
            }

            ModelState.AddModelError(
                string.Empty,
                "Unable to process your request. Please try again.");
        }
        catch (HttpRequestException)
        {
            ModelState.AddModelError(
                string.Empty,
                "The password reset service is currently unavailable.");
        }
        catch (TaskCanceledException)
        {
            ModelState.AddModelError(
                string.Empty,
                "The request timed out. Please try again.");
        }

        return View(model);
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult ForgotPasswordConfirmation()
    {
        return View();
    }

    // ==========================================
    // RESET PASSWORD
    // ==========================================

    [AllowAnonymous]
    [HttpGet]
    public IActionResult ResetPassword(
        string? email,
        string? token)
    {
        Response.Headers["Cache-Control"] = "no-store, no-cache";

        if (string.IsNullOrWhiteSpace(email) ||
            string.IsNullOrWhiteSpace(token))
        {
            TempData["ErrorMessage"] =
                "The password reset link is invalid or incomplete.";

            return RedirectToAction(nameof(Login));
        }

        var model = new ResetPasswordViewModel
        {
            Email = email,
            Token = token
        };

        return View(model);
    }

    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetPassword(
        ResetPasswordViewModel model)
    {
        Response.Headers["Cache-Control"] = "no-store, no-cache";

        if (!ModelState.IsValid)
            return View(model);

        try
        {
            var client = _httpClientFactory.CreateClient("MTMSApi");

            var response = await client.PostAsJsonAsync(
                "api/v1/auth/reset-password",
                new
                {
                    email = model.Email.Trim(),
                    token = model.Token,
                    newPassword = model.NewPassword,
                    confirmPassword = model.ConfirmPassword
                });

            if (response.IsSuccessStatusCode)
            {
                TempData["SuccessMessage"] =
                    "Your password has been reset successfully. You can now log in.";

                return RedirectToAction(nameof(Login));
            }

            var errorMessage = await ReadApiMessageAsync(response);

            ModelState.AddModelError(
                string.Empty,
                errorMessage ??
                "The password reset link is invalid or expired, or the password does not meet the requirements.");
        }
        catch (HttpRequestException)
        {
            ModelState.AddModelError(
                string.Empty,
                "The password reset service is currently unavailable.");
        }
        catch (TaskCanceledException)
        {
            ModelState.AddModelError(
                string.Empty,
                "The request timed out. Please try again.");
        }

        model.NewPassword = string.Empty;
        model.ConfirmPassword = string.Empty;

        return View(model);
    }

    // ==========================================
    // LOGIN HISTORY
    // ==========================================

    [Authorize]
    [HttpGet]
    public async Task<IActionResult> LoginHistory()
    {
        var user = await _userManager.GetUserAsync(User);

        if (user == null)
            return RedirectToAction(nameof(Login));

        var history =
            await _userLoginHistoryService.GetUserHistoryAsync(
                user.Id,
                take: 50,
                cancellationToken: HttpContext.RequestAborted);

        var model = history.Select(item => new LoginHistoryViewModel
        {
            LoginAtUtc = item.LoginAtUtc,
            IpAddress = item.IpAddress,
            Browser = item.Browser,
            OperatingSystem = item.OperatingSystem,
            LoginMethod = item.LoginMethod,
            IsSuccessful = item.IsSuccessful,
            FailureReason = item.FailureReason
        }).ToList();

        return View(model);
    }

    // ==========================================
    // LOGOUT
    // ==========================================

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        var userId = _userManager.GetUserId(User);

        var sessionIdValue =
            User.FindFirstValue(SessionIdClaimType);

        if (!string.IsNullOrWhiteSpace(userId) &&
            Guid.TryParse(sessionIdValue, out var sessionId))
        {
            await _userSessionService.RevokeSessionAsync(
                sessionId,
                userId,
                HttpContext.RequestAborted);
        }

        await _signInManager.SignOutAsync();

        return RedirectToAction(nameof(Login));
    }

    // ==========================================
    // REGISTRATION
    // ==========================================

    [AllowAnonymous]
    [HttpGet]
    public IActionResult Register()
    {
        return View(new RegistrationViewModel());
    }

    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(
        RegistrationViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        try
        {
            var client = _httpClientFactory.CreateClient("MTMSApi");

            var response = await client.PostAsJsonAsync(
                "api/v1/auth/register",
                new
                {
                    fullName = model.FullName.Trim(),
                    email = model.Email.Trim(),
                    password = model.Password
                });

            if (response.IsSuccessStatusCode)
            {
                return RedirectToAction(
                    nameof(RegistrationConfirmation),
                    new { email = model.Email.Trim() });
            }

            var error = await ReadApiMessageAsync(response);

            ModelState.AddModelError(
                string.Empty,
                string.IsNullOrWhiteSpace(error)
                    ? "Registration could not be completed. Please check your details."
                    : error);

            model.Password = string.Empty;
            model.ConfirmPassword = string.Empty;

            return View(model);
        }
        catch (HttpRequestException)
        {
            ModelState.AddModelError(
                string.Empty,
                "Unable to connect to the registration service. Please try again.");

            return View(model);
        }
        catch (TaskCanceledException)
        {
            ModelState.AddModelError(
                string.Empty,
                "The registration request timed out. Please try again.");

            return View(model);
        }
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult RegistrationConfirmation(string? email)
    {
        ViewBag.Email = email;
        return View();
    }

    // ==========================================
    // EMAIL CONFIRMATION
    // ==========================================

    [AllowAnonymous]
    [HttpGet]
    public IActionResult ConfirmEmail(
        string? userId,
        string? token)
    {
        Response.Headers["Cache-Control"] = "no-store, no-cache";
        Response.Headers["Referrer-Policy"] = "no-referrer";

        if (string.IsNullOrWhiteSpace(userId) ||
            string.IsNullOrWhiteSpace(token))
        {
            return View("EmailConfirmationFailed");
        }

        var model = new ConfirmEmailViewModel
        {
            UserId = userId,
            Token = token
        };

        return View(model);
    }

    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ConfirmEmail(
        ConfirmEmailViewModel model)
    {
        Response.Headers["Cache-Control"] = "no-store, no-cache";
        Response.Headers["Referrer-Policy"] = "no-referrer";

        if (string.IsNullOrWhiteSpace(model.UserId) ||
            string.IsNullOrWhiteSpace(model.Token))
        {
            return View("EmailConfirmationFailed");
        }

        try
        {
            var client = _httpClientFactory.CreateClient("MTMSApi");

            var response = await client.PostAsJsonAsync(
                "api/v1/auth/confirm-email",
                new
                {
                    userId = model.UserId,
                    token = model.Token
                });

            if (response.IsSuccessStatusCode)
            {
                return RedirectToAction(nameof(EmailConfirmed));
            }

            return View("EmailConfirmationFailed");
        }
        catch (HttpRequestException)
        {
            return View("EmailConfirmationFailed");
        }
        catch (TaskCanceledException)
        {
            return View("EmailConfirmationFailed");
        }
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult EmailConfirmed()
    {
        return View();
    }
    // ==========================================
    // RESEND EMAIL CONFIRMATION
    // ==========================================

    [AllowAnonymous]
    [HttpGet]
    public IActionResult ResendConfirmation()
    {
        return View(new ResendConfirmationViewModel());
    }

    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResendConfirmation(
        ResendConfirmationViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        try
        {
            var client = _httpClientFactory.CreateClient("MTMSApi");

            var response = await client.PostAsJsonAsync(
                "api/v1/auth/resend-confirmation",
                new
                {
                    email = model.Email.Trim()
                });

            if (response.IsSuccessStatusCode)
            {
                return RedirectToAction(
                    nameof(ResendConfirmationConfirmation));
            }

            ModelState.AddModelError(
                string.Empty,
                "Unable to process your request. Please try again.");

            return View(model);
        }
        catch (HttpRequestException)
        {
            ModelState.AddModelError(
                string.Empty,
                "Unable to connect to the email service. Please try again.");

            return View(model);
        }
        catch (TaskCanceledException)
        {
            ModelState.AddModelError(
                string.Empty,
                "The request timed out. Please try again.");

            return View(model);
        }
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult ResendConfirmationConfirmation()
    {
        return View();
    }

    // ==========================================
    // MVC SESSION CREATION
    // ==========================================

    private async Task CreateMvcSessionAsync(
        ApplicationUser user,
        string loginMethod,
        bool isPersistent)
    {
        var (browser, operatingSystem) = GetClientDetails();

        var session = await _userSessionService.CreateSessionAsync(
            userId: user.Id,
            familyId: null,
            authenticationType: "MVC",
            loginMethod: loginMethod,
            expiresAtUtc: DateTime.UtcNow.AddMinutes(30),
            ipAddress: HttpContext.Connection.RemoteIpAddress?.ToString(),
            browser: browser,
            operatingSystem: operatingSystem,
            cancellationToken: HttpContext.RequestAborted);

        var claims = new[]
        {
            new Claim(
                SessionIdClaimType,
                session.Id.ToString())
        };

        await _signInManager.SignInWithClaimsAsync(
            user,
            isPersistent,
            claims);
    }

    // ==========================================
    // LOGIN HISTORY + SECURITY DETECTION
    // ==========================================

    private async Task RecordLoginHistoryAsync(
        ApplicationUser user,
        string loginMethod,
        bool isSuccessful,
        string? failureReason = null)
    {
        var (browser, operatingSystem) = GetClientDetails();

        var loginHistory = new MTMS.Domain.Entities.UserLoginHistory
        {
            UserId = user.Id,
            Email = user.Email ?? user.UserName ?? string.Empty,
            IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString(),
            Browser = browser,
            OperatingSystem = operatingSystem,
            LoginMethod = loginMethod,
            IsSuccessful = isSuccessful,
            FailureReason = failureReason
        };

        await _userLoginHistoryService.RecordAsync(
            loginHistory,
            HttpContext.RequestAborted);

        await _securityDetectionService.DetectSuspiciousActivityAsync(
            loginHistory,
            HttpContext.RequestAborted);
    }

    private (string Browser, string OperatingSystem) GetClientDetails()
    {
        var userAgent = Request.Headers.UserAgent.ToString();

        var browser =
            userAgent.Contains("Edg/", StringComparison.OrdinalIgnoreCase)
                ? "Microsoft Edge"
            : userAgent.Contains("Chrome/", StringComparison.OrdinalIgnoreCase)
                ? "Google Chrome"
            : userAgent.Contains("Firefox/", StringComparison.OrdinalIgnoreCase)
                ? "Mozilla Firefox"
            : userAgent.Contains("Safari/", StringComparison.OrdinalIgnoreCase)
                ? "Safari"
            : "Unknown";

        var operatingSystem =
            userAgent.Contains("Windows", StringComparison.OrdinalIgnoreCase)
                ? "Windows"
            : userAgent.Contains("Android", StringComparison.OrdinalIgnoreCase)
                ? "Android"
            : userAgent.Contains("iPhone", StringComparison.OrdinalIgnoreCase) ||
              userAgent.Contains("iPad", StringComparison.OrdinalIgnoreCase)
                ? "iOS"
            : userAgent.Contains("Mac OS", StringComparison.OrdinalIgnoreCase)
                ? "macOS"
            : userAgent.Contains("Linux", StringComparison.OrdinalIgnoreCase)
                ? "Linux"
            : "Unknown";

        return (browser, operatingSystem);
    }

    // ==========================================
    // API RESPONSE HELPER
    // ==========================================

    private static async Task<string?> ReadApiMessageAsync(
        HttpResponseMessage response)
    {
        try
        {
            await using var stream =
                await response.Content.ReadAsStreamAsync();

            using var document =
                await JsonDocument.ParseAsync(stream);

            if (document.RootElement.TryGetProperty(
                    "message",
                    out var message))
            {
                return message.GetString();
            }
        }
        catch (JsonException)
        {
            // Use the default error message for non-JSON responses.
        }

        return null;
    }

    // ==========================================
    // ACCESS DENIED
    // ==========================================

    [AllowAnonymous]
    [HttpGet]
    public IActionResult AccessDenied()
    {
        return View();
    }

    // ==========================================
    // HELPERS
    // ==========================================

    private string GetSafeReturnUrl(string? returnUrl)
    {
        if (!string.IsNullOrWhiteSpace(returnUrl) &&
            Url.IsLocalUrl(returnUrl))
        {
            return returnUrl;
        }

        return Url.Action("Index", "Home")!;
    }

    private IActionResult RedirectToLocal(string? returnUrl)
    {
        return LocalRedirect(GetSafeReturnUrl(returnUrl));
    }
}
