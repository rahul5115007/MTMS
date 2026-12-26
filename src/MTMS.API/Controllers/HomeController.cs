
using Asp.Versioning;
using Microsoft.AspNetCore.Mvc;

namespace MTMS.API.Controllers;

[ApiController]
[ApiVersion(1.0)]
[Route("api/v{version:apiVersion}/[controller]")]
public class HomeController : ControllerBase
{
    [HttpGet]
    public IActionResult Get()
    {
        return Ok(new
        {
            message = "Welcome to MTMS API",
            application = "Metro Token Management System",
            version = "v1",
            documentation = "/openapi/v1.json"
        });
    }
}
