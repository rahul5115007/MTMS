

using Asp.Versioning;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using MTMS.API.Configuration;
using MTMS.API.Services;
using MTMS.Application.Interfaces;
using MTMS.Infrastructure;
using MTMS.Infrastructure.Data;
using MTMS.Infrastructure.Identity;
using Serilog;
using Serilog.Events;
using System.Security.Claims;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);


// =====================================================
// 1. SERILOG CONFIGURATION
// =====================================================

var logDirectory = Path.Combine(
    builder.Environment.ContentRootPath,
    "Logs");

Directory.CreateDirectory(logDirectory);

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
    .MinimumLevel.Override(
        "Microsoft.AspNetCore.Hosting.Diagnostics",
        LogEventLevel.Information)
    .Enrich.FromLogContext()
    .Enrich.WithProperty("Application", "MTMS.API")
    .WriteTo.Console()
    .WriteTo.File(
        Path.Combine(logDirectory, "mtms-api-.log"),
        rollingInterval: RollingInterval.Day,
        retainedFileCountLimit: 30,
        shared: true,
        flushToDiskInterval: TimeSpan.FromSeconds(1))
    .CreateLogger();

builder.Logging.ClearProviders();
builder.Host.UseSerilog();

// =====================================================
// 2. JWT SETTINGS
// =====================================================

builder.Services.Configure<JwtSettings>(
    builder.Configuration.GetSection("JwtSettings"));

var jwtSettings = builder.Configuration
    .GetRequiredSection("JwtSettings")
    .Get<JwtSettings>()
    ?? throw new InvalidOperationException(
        "JWT settings are missing.");

if (string.IsNullOrWhiteSpace(jwtSettings.Issuer) ||
    string.IsNullOrWhiteSpace(jwtSettings.Audience) ||
    string.IsNullOrWhiteSpace(jwtSettings.SecretKey))
{
    throw new InvalidOperationException(
        "JWT issuer, audience and secret key must be configured.");
}

byte[] keyBytes;

try
{
    keyBytes = Convert.FromBase64String(jwtSettings.SecretKey);
}
catch (FormatException)
{
    throw new InvalidOperationException(
        "JWT secret key must be a valid Base64 value.");
}

if (keyBytes.Length < 32)
{
    throw new InvalidOperationException(
        "JWT secret key must contain at least 32 bytes.");
}

var signingKey = new SymmetricSecurityKey(keyBytes);

// =====================================================
// 3. ERROR HANDLING
// =====================================================

builder.Services.AddProblemDetails();

// =====================================================
// 4. CONTROLLERS AND SWAGGER / OPENAPI
// =====================================================

builder.Services.AddControllers();

builder.Services.AddOpenApi();

builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "MTMS API",
        Version = "v1",
        Description =
            "Metro Token Management System REST API"
    });

    options.AddSecurityDefinition(
        "Bearer",
        new OpenApiSecurityScheme
        {
            Name = "Authorization",
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            In = ParameterLocation.Header,
            Description =
                "Enter your JWT access token."
        });

    options.AddSecurityRequirement(document =>
        new OpenApiSecurityRequirement
        {
            [new OpenApiSecuritySchemeReference(
                "Bearer", document)] = []
        });
});

// =====================================================
// 5. CORS
// =====================================================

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

// =====================================================
// 6. RATE LIMITING
// =====================================================

builder.Services.AddRateLimiter(options =>
{
    options.GlobalLimiter =
        PartitionedRateLimiter.Create<HttpContext, string>(
            httpContext =>
                CreateIpRateLimitPartition(
                    httpContext,
                    100,
                    TimeSpan.FromMinutes(1)));

    options.AddPolicy("Login", context =>
        CreateIpRateLimitPartition(
            context, 10, TimeSpan.FromMinutes(1)));

    options.AddPolicy("RequestEmailOtp", context =>
        CreateIpRateLimitPartition(
            context, 3, TimeSpan.FromMinutes(5)));

    options.AddPolicy("VerifyEmailOtp", context =>
        CreateIpRateLimitPartition(
            context, 5, TimeSpan.FromMinutes(1)));

    options.AddPolicy("VerifyMfa", context =>
        CreateIpRateLimitPartition(
            context, 5, TimeSpan.FromMinutes(1)));

    options.AddPolicy("Register", context =>
        CreateIpRateLimitPartition(
            context, 5, TimeSpan.FromMinutes(10)));

    options.AddPolicy("ForgotPassword", context =>
        CreateIpRateLimitPartition(
            context, 3, TimeSpan.FromMinutes(5)));

    options.AddPolicy("ResendConfirmation", context =>
        CreateIpRateLimitPartition(
            context, 3, TimeSpan.FromMinutes(5)));

    options.AddPolicy("ResetPassword", context =>
        CreateIpRateLimitPartition(
            context, 5, TimeSpan.FromMinutes(5)));

    options.RejectionStatusCode =
        StatusCodes.Status429TooManyRequests;
});

// =====================================================
// 7. API VERSIONING
// =====================================================

builder.Services
    .AddApiVersioning(options =>
    {
        options.DefaultApiVersion = new ApiVersion(1, 0);
        options.ApiVersionReader = new UrlSegmentApiVersionReader();
        options.AssumeDefaultVersionWhenUnspecified = false;
        options.ReportApiVersions = true;
    })
    .AddMvc();

// =====================================================
// 8. DATABASE AND INFRASTRUCTURE
// =====================================================

builder.Services.AddMTMSInfrastructure(
    builder.Configuration);

// =====================================================
// 9. IDENTITY
// =====================================================

builder.Services
    .AddIdentityCore<ApplicationUser>(options =>
    {
        options.Lockout.MaxFailedAccessAttempts = 5;

        options.Lockout.DefaultLockoutTimeSpan =
            TimeSpan.FromMinutes(15);

        options.Lockout.AllowedForNewUsers = true;
    })
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<MTMSDbContext>()
    .AddDefaultTokenProviders();

// =====================================================
// 10. JWT AND REFRESH TOKEN SERVICES
// =====================================================

builder.Services.AddScoped<IJwtTokenService, JwtTokenService>();

builder.Services.AddScoped<IRefreshTokenService, RefreshTokenService>();

// =====================================================
// 11. JWT AUTHENTICATION
// =====================================================

builder.Services
    .AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme =
            JwtBearerDefaults.AuthenticationScheme;

        options.DefaultChallengeScheme =
            JwtBearerDefaults.AuthenticationScheme;
    })
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters =
            new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = jwtSettings.Issuer,

                ValidateAudience = true,
                ValidAudience = jwtSettings.Audience,

                ValidateIssuerSigningKey = true,
                IssuerSigningKey = signingKey,

                ValidateLifetime = true,
                ClockSkew = TimeSpan.FromSeconds(30),

                NameClaimType = ClaimTypes.NameIdentifier,
                RoleClaimType = ClaimTypes.Role
            };

        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = async context =>
            {
                var principal = context.Principal;

                var sessionIdClaim = principal?
                    .FindFirst("mtms_session_id")?.Value;

                var userId = principal?
                    .FindFirst(ClaimTypes.NameIdentifier)?.Value;

                if (!Guid.TryParse(
                        sessionIdClaim,
                        out var sessionId) ||
                    string.IsNullOrWhiteSpace(userId))
                {
                    context.Fail(
                        "Invalid access token session information.");

                    return;
                }

                var sessionService =
                    context.HttpContext.RequestServices
                        .GetRequiredService<IUserSessionService>();

                var isValid =
                    await sessionService.ValidateAndUpdateActivityAsync(
                        sessionId,
                        userId,
                        TimeSpan.FromMinutes(30),
                        TimeSpan.FromMinutes(5),
                        context.HttpContext.RequestAborted);

                if (!isValid)
                {
                    context.Fail(
                        "API session is invalid, expired or revoked.");
                }
            }
        };
    });

// =====================================================
// 12. AUTHORIZATION
// =====================================================

builder.Services.AddAuthorization();

builder.Services
    .AddDataProtection()
    .SetApplicationName("MTMS");

// =====================================================
// 13. BUILD APPLICATION
// =====================================================

var app = builder.Build();

// =====================================================
// 14. EXCEPTION HANDLING
// =====================================================

app.UseExceptionHandler(errorApp =>
{
    errorApp.Run(async context =>
    {
        var exceptionFeature =
            context.Features.Get<
                Microsoft.AspNetCore.Diagnostics.IExceptionHandlerFeature>();

        var logger = context.RequestServices
            .GetRequiredService<ILogger<Program>>();

        if (exceptionFeature?.Error is not null)
        {
            logger.LogError(
                exceptionFeature.Error,
                "Unhandled API exception. Path: {Path}",
                context.Request.Path);
        }

        context.Response.StatusCode =
            StatusCodes.Status500InternalServerError;

        await Results.Problem(
            statusCode: StatusCodes.Status500InternalServerError,
            title: "An error occurred while processing your request.")
            .ExecuteAsync(context);
    });
});

app.UseStatusCodePages();

// =====================================================
// 15. PRODUCTION HSTS
// =====================================================

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

// =====================================================
// 16. HTTP SECURITY HEADERS
// =====================================================

app.Use(async (context, next) =>
{
    context.Response.Headers["X-Content-Type-Options"] =
        "nosniff";

    context.Response.Headers["X-Frame-Options"] =
        "DENY";

    context.Response.Headers["Referrer-Policy"] =
        "strict-origin-when-cross-origin";

    context.Response.Headers["Permissions-Policy"] =
        "camera=(), microphone=(), geolocation=()";

    context.Response.Headers["Content-Security-Policy-Report-Only"] =
        "default-src 'none'; " +
        "base-uri 'none'; " +
        "object-src 'none'; " +
        "frame-ancestors 'none'; " +
        "form-action 'none';";

    await next();
});

// =====================================================
// 17. SWAGGER UI AND OPENAPI
// =====================================================

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();

    app.UseSwagger();

    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint(
            "/swagger/v1/swagger.json",
            "MTMS API v1");

        options.RoutePrefix = "swagger";
    });
}

// =====================================================
// 18. MIDDLEWARE PIPELINE
// =====================================================

app.UseHttpsRedirection();

app.UseRouting();

app.UseCors("MTMSCorsPolicy");

app.UseRateLimiter();

app.UseAuthentication();

app.UseAuthorization();

// =====================================================
// 19. SERILOG HTTP REQUEST LOGGING
// =====================================================

app.UseSerilogRequestLogging(options =>
{
    options.MessageTemplate =
        "HTTP {RequestMethod} {RequestPath} responded {StatusCode} in {Elapsed:0.0000} ms";

    options.GetLevel = (context, elapsed, exception) =>
    {
        if (exception != null ||
            context.Response.StatusCode >= 500)
        {
            return LogEventLevel.Error;
        }

        if (context.Response.StatusCode >= 400)
        {
            return LogEventLevel.Warning;
        }

        return LogEventLevel.Information;
    };

    options.EnrichDiagnosticContext = (diagnosticContext, context) =>
    {
        diagnosticContext.Set(
            "RequestHost",
            context.Request.Host.Value);

        diagnosticContext.Set(
            "RequestScheme",
            context.Request.Scheme);
    };
});

// =====================================================
// 20. MAP CONTROLLERS
// =====================================================

app.MapControllers();

app.Run();

// =====================================================
// 21. RATE LIMIT HELPER
// =====================================================

static RateLimitPartition<string> CreateIpRateLimitPartition(
    HttpContext httpContext,
    int permitLimit,
    TimeSpan window)
{
    var ipAddress =
        httpContext.Connection.RemoteIpAddress?.ToString()
        ?? "unknown";

    return RateLimitPartition.GetFixedWindowLimiter(
        ipAddress,
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = permitLimit,
            Window = window,
            QueueLimit = 0,
            AutoReplenishment = true
        });
}
