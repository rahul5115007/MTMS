
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MTMS.Application.Interfaces;
using MTMS.Infrastructure;
using MTMS.Infrastructure.Data;
using MTMS.Infrastructure.Identity;
using MTMS.Infrastructure.Services;

var builder = WebApplication.CreateBuilder(args);

// ==========================================
// 1. SHARED INFRASTRUCTURE CONFIGURATION
// ==========================================

builder.Services.AddMTMSInfrastructure(
    builder.Configuration);

// ==========================================
// 2. ASP.NET CORE IDENTITY CONFIGURATION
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
// 3. COOKIE AUTHENTICATION CONFIGURATION
// ==========================================

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.LogoutPath = "/Account/Logout";
    options.AccessDeniedPath = "/Account/AccessDenied";

    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
    options.SlidingExpiration = true;
});

// ==========================================
// 4. GOOGLE OAUTH AUTHENTICATION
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
// 5. MVC CONFIGURATION
// ==========================================

builder.Services.AddControllersWithViews();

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

var app = builder.Build();

// ==========================================
// 6. IDENTITY DATA SEEDING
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
// 7. DATABASE CONNECTION CHECK
// ==========================================

using (var scope = app.Services.CreateScope())
{
    var dbContext =
        scope.ServiceProvider.GetRequiredService<MTMSDbContext>();

    var canConnect =
        await dbContext.Database.CanConnectAsync();

    Console.WriteLine(
        canConnect
            ? "MTMS database connection successful."
            : "MTMS database connection failed.");
}

// ==========================================
// 8. HTTP REQUEST PIPELINE
// ==========================================

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseRouting();

app.UseAuthentication();

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();

public partial class Program { }
