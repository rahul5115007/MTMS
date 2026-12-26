
using Asp.Versioning;
using Microsoft.AspNetCore.Mvc;
using MTMS.API.Models;

namespace MTMS.API.Controllers;

[ApiController]
[ApiVersion(1.0)]
[Route("api/v{version:apiVersion}/[controller]")]
public class ValidationController : ControllerBase
{
    [HttpPost]
    public IActionResult TestValidation(
        [FromBody] TestValidationRequest request)
    {
        return Ok(new
        {
            message = "Validation successful.",
            name = request.Name,
            age = request.Age
        });
    }
}
