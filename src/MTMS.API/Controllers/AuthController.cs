
using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using MTMS.API.DTOs;
using MTMS.API.Services;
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

    public AuthController(
        UserManager<ApplicationUser> userManager,
        IJwtTokenService jwtTokenService,
        IRefreshTokenService refreshTokenService)
    {
        _userManager = userManager;
        _jwtTokenService = jwtTokenService;
        _refreshTokenService = refreshTokenService;
    }

    // LOGIN
    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<IActionResult> Login(
        [FromBody] LoginRequest request)
    {
        var user = await _userManager.FindByEmailAsync(
            request.Email);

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

        var (accessToken, accessExpiresAt) =
            await _jwtTokenService.CreateAccessTokenAsync(user);

        var refreshToken =
            await _refreshTokenService.CreateAsync(user.Id);

        var roles = await _userManager.GetRolesAsync(user);

        var response = new LoginResponse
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

        return Ok(response);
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

        if (user == null || !user.IsActive)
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
}
