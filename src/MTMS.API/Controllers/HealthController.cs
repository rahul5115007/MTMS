
using Asp.Versioning;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MTMS.Infrastructure.Data;

namespace MTMS.API.Controllers;

[ApiController]
[ApiVersion(1.0)]
[Route("api/v{version:apiVersion}/[controller]")]
public class HealthController : ControllerBase
{
    private readonly MTMSDbContext _dbContext;

    public HealthController(MTMSDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet]
    public IActionResult Get()
    {
        return Ok(new
        {
            status = "Healthy",
            application = "MTMS.API",
            version = "v1"
        });
    }

    [HttpGet("database")]
    public async Task<IActionResult> CheckDatabase(
        CancellationToken cancellationToken)
    {
        bool canConnect = await _dbContext.Database
            .CanConnectAsync(cancellationToken);

        if (!canConnect)
        {
            return StatusCode(503, new
            {
                status = "Unhealthy",
                database = "MTMSDB",
                connection = "Failed"
            });
        }

        return Ok(new
        {
            status = "Healthy",
            database = "MTMSDB",
            connection = "Successful"
        });
    }
}
