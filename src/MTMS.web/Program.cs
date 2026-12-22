
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MTMS.Infrastructure.Data;
using MTMS.Infrastructure.Identity;
using MTMS.Application.Interfaces;
using MTMS.Infrastructure.Services;

var builder = WebApplication.CreateBuilder(args);

// ==========================================
// 1. DATABASE CONFIGURATION
// ==========================================

builder.Services.AddDbContext<MTMSDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("MTMSConnection")));

// ==========================================
// 2. ASP.NET CORE IDENTITY CONFIGURATION
// ==========================================

builder.Services
    .AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        // Password requirements
        options.Password.RequiredLength = 8;
        options.Password.RequireDigit = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireNonAlphanumeric = true;

        // User account requirements
        options.User.RequireUniqueEmail = true;

        // Account lockout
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

// Login cookie configuration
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
// 3. EXISTING MTMS SERVICE REGISTRATIONS
// ==========================================

builder.Services.AddScoped<IStationService, StationService>();
builder.Services.AddScoped<IMetroLineService, MetroLineService>();
builder.Services.AddScoped<IStationLineService, StationLineService>();
builder.Services.AddScoped<IFarePolicyService, FarePolicyService>();
builder.Services.AddScoped<IFareSlabService, FareSlabService>();
builder.Services.AddScoped<IFareRuleService, FareRuleService>();
builder.Services.AddScoped<IHolidayCalendarService, HolidayCalendarService>();
builder.Services.AddScoped<IStationRouteService, StationRouteService>();
builder.Services.AddScoped<IRouteCalculationService, RouteCalculationService>();
builder.Services.AddScoped<IFareCalculationService, FareCalculationService>();
builder.Services.AddScoped<ITokenIssuanceService, TokenIssuanceService>();
builder.Services.AddScoped<ITokenManagementService, TokenManagementService>();
builder.Services.AddScoped<IGateValidationService, GateValidationService>();

// ==========================================
// 4. MVC CONFIGURATION
// ==========================================

builder.Services.AddControllersWithViews();

var app = builder.Build();


using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;

    var roleManager = services
        .GetRequiredService<RoleManager<IdentityRole>>();

    var userManager = services
        .GetRequiredService<UserManager<ApplicationUser>>();

    await IdentitySeeder.SeedRolesAsync(roleManager);

    await IdentitySeeder.SeedAdminAsync(
        userManager,
        app.Configuration);

    await IdentitySeeder.SeedOperatorAsync(
    userManager,
    app.Configuration);
}


// ==========================================
// 5. DATABASE CONNECTION CHECK
// ==========================================

using (var scope = app.Services.CreateScope())
{
    var dbContext =
        scope.ServiceProvider.GetRequiredService<MTMSDbContext>();

    var canConnect = await dbContext.Database.CanConnectAsync();

    Console.WriteLine(
        canConnect
            ? "MTMS database connection successful."
            : "MTMS database connection failed.");
}

// ==========================================
// 6. HTTP REQUEST PIPELINE
// ==========================================

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseRouting();

// Authentication must run before authorization
app.UseAuthentication();

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();

public partial class Program { }