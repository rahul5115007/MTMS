
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using MTMS.Infrastructure.Identity;

namespace MTMS.Infrastructure.Identity;

public static class IdentitySeeder
{
    public static async Task SeedRolesAsync(
        RoleManager<IdentityRole> roleManager)
    {
        string[] roles = { "Admin", "Operator" };

        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                var result = await roleManager.CreateAsync(
                    new IdentityRole(role));

                if (!result.Succeeded)
                {
                    throw new Exception(
                        $"Failed to create role {role}: " +
                        string.Join(", ",
                            result.Errors.Select(e => e.Description)));
                }
            }
        }
    }

    public static async Task SeedAdminAsync(
        UserManager<ApplicationUser> userManager,
        IConfiguration configuration)
    {
        var email = configuration["InitialAdmin:Email"];
        var password = configuration["InitialAdmin:Password"];

        if (string.IsNullOrWhiteSpace(email) ||
            string.IsNullOrWhiteSpace(password))
        {
            throw new InvalidOperationException(
                "Initial Admin credentials are missing from User Secrets.");
        }

        var admin = await userManager.FindByEmailAsync(email);

        if (admin == null)
        {
            admin = new ApplicationUser
            {
                UserName = email,
                Email = email,
                FullName = "MTMS Administrator",
                EmailConfirmed = true,
                IsActive = true
            };

            var result = await userManager.CreateAsync(
                admin, password);

            if (!result.Succeeded)
            {
                throw new Exception(
                    "Admin creation failed: " +
                    string.Join(", ",
                        result.Errors.Select(e => e.Description)));
            }
        }

        if (!await userManager.IsInRoleAsync(admin, "Admin"))
        {
            var roleResult = await userManager.AddToRoleAsync(
                admin, "Admin");

            if (!roleResult.Succeeded)
            {
                throw new Exception(
                    "Admin role assignment failed: " +
                    string.Join(", ",
                        roleResult.Errors.Select(e => e.Description)));
            }
        }
    }
    public static async Task SeedOperatorAsync(
    UserManager<ApplicationUser> userManager,
    IConfiguration configuration)
    {
        var email = configuration["InitialOperator:Email"];
        var password = configuration["InitialOperator:Password"];

        if (string.IsNullOrWhiteSpace(email) ||
            string.IsNullOrWhiteSpace(password))
        {
            throw new InvalidOperationException(
                "Initial Operator credentials are missing from User Secrets.");
        }

        var operatorUser = await userManager.FindByEmailAsync(email);

        if (operatorUser == null)
        {
            operatorUser = new ApplicationUser
            {
                UserName = email,
                Email = email,
                FullName = "MTMS Operator",
                EmailConfirmed = true,
                IsActive = true
            };

            var result = await userManager.CreateAsync(
                operatorUser, password);

            if (!result.Succeeded)
            {
                throw new Exception(
                    "Operator creation failed: " +
                    string.Join(", ",
                        result.Errors.Select(e => e.Description)));
            }
        }

        if (!await userManager.IsInRoleAsync(operatorUser, "Operator"))
        {
            var roleResult = await userManager.AddToRoleAsync(
                operatorUser, "Operator");

            if (!roleResult.Succeeded)
            {
                throw new Exception(
                    "Operator role assignment failed: " +
                    string.Join(", ",
                        roleResult.Errors.Select(e => e.Description)));
            }
        }
    }
}
