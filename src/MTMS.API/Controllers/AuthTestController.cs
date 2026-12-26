
using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace MTMS.API.Controllers;

[ApiController]
[ApiVersion(1.0)]
[Route("api/v{version:apiVersion}/[controller]")]
[Authorize]
public class AuthTestController : ControllerBase
{
    [HttpGet]
    public IActionResult Get()
    {
        return Ok(new
        {
            message = "JWT authentication successful.",
            userId = User.FindFirstValue(ClaimTypes.NameIdentifier),
            roles = User.FindAll(ClaimTypes.Role)
                .Select(claim => claim.Value)
        });
    }

    [HttpGet("admin")]
    [Authorize(Roles = "Admin")]
    public IActionResult AdminOnly()
    {
        return Ok(new
        {
            message = "Admin access successful."
        });
    }

    [HttpGet("operator")]
    [Authorize(Roles = "Operator")]
    public IActionResult OperatorOnly()
    {
        return Ok(new
        {
            message = "Operator access successful."
        });
    }
}
