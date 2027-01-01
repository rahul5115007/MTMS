
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MTMS.Application.Interfaces;
using MTMS.Infrastructure;
using MTMS.Infrastructure.Data;
using MTMS.Infrastructure.Identity;
using Serilog;
using Serilog.Events;

var builder = WebApplication.CreateBuilder(args);

// ==========================================
// 1. SERILOG CONFIGURATION
// ==========================================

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
    .Enrich.WithProperty("Application", "MTMS.Web")
    .WriteTo.Console()
    .WriteTo.File(
        Path.Combine(logDirectory, "mtms-web-.log"),
        rollingInterval: RollingInterval.Day,
        retainedFileCountLimit: 30,
        shared: true,
        flushToDiskInterval: TimeSpan.FromSeconds(1))
    .CreateLogger();

builder.Logging.ClearProviders();
builder.Host.UseSerilog();

// ==========================================
// 2. SHARED INFRASTRUCTURE CONFIGURATION
// ==========================================

builder.Services.AddMTMSInfrastructure(
    builder.Configuration);

// ==========================================
// 3. ASP.NET CORE IDENTITY CONFIGURATION
// ==========================================

builder.Services
    .AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        options.Password.RequiredLength = 8;
        options.Password.RequireDigit = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireNonAlphanumeric = true;

        options.User.RequireUniqueEmail = true;

        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan =
            TimeSpan.FromMinutes(15);

        options.Lockout.AllowedForNewUsers = true;
    })
    .AddEntityFrameworkStores<MTMSDbContext>()
    .AddDefaultTokenProviders();

builder.Services.Configure<SecurityStampValidatorOptions>(options =>
{
    options.ValidationInterval = TimeSpan.Zero;
});

// ==========================================
// 4. COOKIE AUTHENTICATION CONFIGURATION
// ==========================================

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.LogoutPath = "/Account/Logout";
    options.AccessDeniedPath = "/Account/AccessDenied";

    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.Cookie.SameSite = SameSiteMode.Lax;

    options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
    options.SlidingExpiration = true;

    options.Events.OnValidatePrincipal = async context =>
    {
        const string sessionClaimType = "mtms_session_id";

        var sessionClaim =
            context.Principal?.FindFirst(sessionClaimType);

        await SecurityStampValidator.ValidatePrincipalAsync(context);

        if (context.Principal?.Identity?.IsAuthenticated != true)
            return;

        if (sessionClaim != null)
        {
            var identity =
                context.Principal.Identity as ClaimsIdentity;

            if (identity != null &&
                !identity.HasClaim(
                    sessionClaimType,
                    sessionClaim.Value))
            {
                identity.AddClaim(
                    new Claim(sessionClaimType, sessionClaim.Value));
            }
        }

        var sessionIdValue =
            context.Principal.FindFirst(sessionClaimType)?.Value;

        var userId =
            context.Principal.FindFirst(
                ClaimTypes.NameIdentifier)?.Value;

        if (!Guid.TryParse(sessionIdValue, out var sessionId) ||
            string.IsNullOrWhiteSpace(userId))
        {
            context.RejectPrincipal();

            await context.HttpContext.SignOutAsync(
                IdentityConstants.ApplicationScheme);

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
            context.RejectPrincipal();

            await context.HttpContext.SignOutAsync(
                IdentityConstants.ApplicationScheme);
        }
    };
});

// ==========================================
// 5. GOOGLE OAUTH AUTHENTICATION
// ==========================================

builder.Services
    .AddAuthentication()
    .AddGoogle(options =>
    {
        options.ClientId =
            builder.Configuration["Authentication:Google:ClientId"]
            ?? throw new InvalidOperationException(
                "Google Client ID is not configured.");

        options.ClientSecret =
            builder.Configuration["Authentication:Google:ClientSecret"]
            ?? throw new InvalidOperationException(
                "Google Client Secret is not configured.");

        options.SignInScheme =
            IdentityConstants.ExternalScheme;

        options.CallbackPath = "/signin-google";

        options.Scope.Add("email");
        options.Scope.Add("profile");

        options.SaveTokens = false;

        options.ClaimActions.MapJsonKey(
            "urn:google:verified_email",
            "verified_email",
            "boolean");

        options.ClaimActions.MapJsonKey(
            "urn:google:email_verified",
            "email_verified",
            "boolean");
    });

// ==========================================
// 6. MVC CONFIGURATION
// ==========================================

builder.Services
    .AddControllersWithViews(options =>
    {
        options.Filters.Add(
            new AutoValidateAntiforgeryTokenAttribute());
    });

builder.Services.AddHttpClient("MTMSApi", client =>
{
    var apiBaseUrl =
        builder.Configuration["WebSettings:ApiBaseUrl"];

    if (string.IsNullOrWhiteSpace(apiBaseUrl))
    {
        throw new InvalidOperationException(
            "WebSettings:ApiBaseUrl is not configured.");
    }

    client.BaseAddress = new Uri(apiBaseUrl);
    client.Timeout = TimeSpan.FromSeconds(30);
});

// ==========================================
// 7. BUILD APPLICATION
// ==========================================

var app = builder.Build();

// ==========================================
// 8. IDENTITY DATA SEEDING
// ==========================================

using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;

    var roleManager =
        services.GetRequiredService<RoleManager<IdentityRole>>();

    var userManager =
        services.GetRequiredService<UserManager<ApplicationUser>>();

    await IdentitySeeder.SeedRolesAsync(roleManager);

    await IdentitySeeder.SeedAdminAsync(
        userManager,
        app.Configuration);

    await IdentitySeeder.SeedOperatorAsync(
        userManager,
        app.Configuration);
}

// ==========================================
// 9. DATABASE CONNECTION CHECK
// ==========================================

using (var scope = app.Services.CreateScope())
{
    var dbContext =
        scope.ServiceProvider.GetRequiredService<MTMSDbContext>();

    var canConnect =
        await dbContext.Database.CanConnectAsync();

    if (canConnect)
    {
        app.Logger.LogInformation(
            "MTMS database connection successful.");
    }
    else
    {
        app.Logger.LogWarning(
            "MTMS database connection failed.");
    }
}

// ==========================================
// 10. HTTP REQUEST PIPELINE
// ==========================================

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

// ==========================================
// 11. SERILOG HTTP REQUEST LOGGING
// ==========================================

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

// ==========================================
// 12. HTTP SECURITY HEADERS
// ==========================================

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
        "default-src 'self'; " +
        "base-uri 'self'; " +
        "object-src 'none'; " +
        "frame-ancestors 'none'; " +
        "form-action 'self';";

    await next();
});

app.UseHttpsRedirection();

app.UseRouting();

app.UseAuthentication();

app.UseAuthorization();

// ==========================================
// 13. STATIC FILES AND MVC ROUTING
// ==========================================

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();

public partial class Program { }
