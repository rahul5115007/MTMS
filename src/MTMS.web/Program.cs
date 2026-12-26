
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MTMS.Infrastructure.Data;
using MTMS.Infrastructure.Identity;
using MTMS.Application.Interfaces;
using MTMS.Infrastructure.Services;
using MTMS.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// ==========================================
// SHARED INFRASTRUCTURE CONFIGURATION
// ==========================================

builder.Services.AddMTMSInfrastructure(
    builder.Configuration);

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