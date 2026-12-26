
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using Asp.Versioning;
using MTMS.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// Configure structured JSON logging.
builder.Logging.ClearProviders();
builder.Logging.AddJsonConsole();

// Register standard API error responses.
builder.Services.AddProblemDetails();

// Register API controllers.
builder.Services.AddControllers();

// Configure CORS.
var allowedOrigins = builder.Configuration
    .GetSection("Cors:AllowedOrigins")
    .Get<string[]>() ?? [];

builder.Services.AddCors(options =>
{
    options.AddPolicy("MTMSCorsPolicy", policy =>
    {
        policy
            .WithOrigins(allowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

// Configure global API rate limiting.
builder.Services.AddRateLimiter(options =>
{
    options.GlobalLimiter =
        PartitionedRateLimiter.Create<HttpContext, string>(
            httpContext =>
                RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey:
                        httpContext.Connection.RemoteIpAddress?.ToString()
                        ?? "unknown",
                    factory: _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 100,
                        Window = TimeSpan.FromMinutes(1),
                        QueueLimit = 0,
                        AutoReplenishment = true
                    }));

    options.RejectionStatusCode =
        StatusCodes.Status429TooManyRequests;
});

// Configure API versioning.
builder.Services
    .AddApiVersioning(options =>
    {
        options.DefaultApiVersion = new ApiVersion(1, 0);
        options.AssumeDefaultVersionWhenUnspecified = true;
        options.ReportApiVersions = true;
    })
    .AddMvc();

// Register shared MTMS infrastructure.
builder.Services.AddMTMSInfrastructure(
    builder.Configuration);

// Register OpenAPI.
builder.Services.AddOpenApi();

var app = builder.Build();

// Configure centralized exception handling.
app.UseExceptionHandler();
app.UseStatusCodePages();

// Configure HTTP pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseRouting();
app.UseCors("MTMSCorsPolicy");
app.UseRateLimiter();
app.MapControllers();

app.Run();
