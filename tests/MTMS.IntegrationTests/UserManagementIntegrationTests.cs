
using System.Net;
using System.Net.Http;
using System.Collections.Generic;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MTMS.Domain.Entities;
using MTMS.Infrastructure.Data;
using MTMS.Infrastructure.Identity;
using MTMS.IntegrationTests.Fixtures;

namespace MTMS.IntegrationTests;

public class UserManagementIntegrationTests
    : IClassFixture<UserManagementTestFixture>
{
    private readonly UserManagementTestFixture _fixture;

    public UserManagementIntegrationTests(
        UserManagementTestFixture fixture)
    {
        _fixture = fixture;
    }

    // --------------------------------------------------
    // HELPER METHODS
    // --------------------------------------------------

    private async Task<ApplicationUser> GetAdminAsync()
    {
        using var scope = _fixture.Factory.Services.CreateScope();

        var userManager =
            scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        return await userManager.FindByEmailAsync(
            "admin.integration@mtms.test")
            ?? throw new InvalidOperationException("Seeded Admin not found.");
    }

    private async Task<ApplicationUser> CreateTestUserAsync(
        string role = "Operator")
    {
        using var scope = _fixture.Factory.Services.CreateScope();

        var userManager =
            scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        var email = $"test.{Guid.NewGuid():N}@mtms.test";

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FullName = "Integration Test User",
            EmailConfirmed = true,
            IsActive = true
        };

        var result = await userManager.CreateAsync(
            user,
            "Test@12345!");

        Assert.True(
            result.Succeeded,
            string.Join(", ", result.Errors.Select(e => e.Description)));

        var roleResult = await userManager.AddToRoleAsync(user, role);

        Assert.True(
            roleResult.Succeeded,
            string.Join(", ", roleResult.Errors.Select(e => e.Description)));

        return user;
    }

    // Important: Always retrieve the user in the same DbContext
    // that performs the update.
    private async Task SetUserActiveAsync(
        string userId,
        bool isActive)
    {
        using var scope = _fixture.Factory.Services.CreateScope();

        var userManager =
            scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        var user = await userManager.FindByIdAsync(userId);

        Assert.NotNull(user);

        user.IsActive = isActive;

        var result = await userManager.UpdateAsync(user);

        Assert.True(
            result.Succeeded,
            string.Join(", ", result.Errors.Select(e => e.Description)));
    }

    private async Task<List<UserAuditLog>> GetAuditLogsAsync(
        string targetUserId)
    {
        using var scope = _fixture.Factory.Services.CreateScope();

        var context =
            scope.ServiceProvider.GetRequiredService<MTMSDbContext>();

        return await context.UserAuditLogs
            .AsNoTracking()
            .Where(x => x.TargetUserId == targetUserId)
            .ToListAsync();
    }

    private async Task<ApplicationUser?> FindUserAsync(string email)
    {
        using var scope = _fixture.Factory.Services.CreateScope();

        var userManager =
            scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        return await userManager.FindByEmailAsync(email);
    }

    private async Task<HttpClient> CreateAdminClientAsync()
    {
        var admin = await GetAdminAsync();

        return _fixture.CreateAuthenticatedClient(
            admin.Id,
            admin.Email!,
            "Admin");
    }

    // --------------------------------------------------
    // 1. INDEX
    // --------------------------------------------------

    [Fact]
    public async Task Index_Admin_ReturnsSuccess()
    {
        using var client = await CreateAdminClientAsync();

        var response = await client.GetAsync(
            "/UserManagement/Index");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    // --------------------------------------------------
    // 2. CREATE GET
    // --------------------------------------------------

    [Fact]
    public async Task CreateGet_Admin_ReturnsSuccess()
    {
        using var client = await CreateAdminClientAsync();

        var response = await client.GetAsync(
            "/UserManagement/Create");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    // --------------------------------------------------
    // 3. CREATE VALID USER
    // --------------------------------------------------

    [Fact]
    public async Task CreatePost_ValidUser_CreatesUserAndAuditLog()
    {
        using var client = await CreateAdminClientAsync();

        var admin = await GetAdminAsync();

        var email = $"created.{Guid.NewGuid():N}@mtms.test";

        var form = new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["FullName"] = "Created Integration User",
                ["Email"] = email,
                ["Password"] = "Test@12345!",
                ["Role"] = "Operator"
            });

        var response = await client.PostAsync(
            "/UserManagement/Create",
            form);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

        var createdUser = await FindUserAsync(email);

        Assert.NotNull(createdUser);
        Assert.Equal("Created Integration User", createdUser.FullName);
        Assert.True(createdUser.IsActive);

        var logs = await GetAuditLogsAsync(createdUser.Id);

        var audit = Assert.Single(logs);

        Assert.Equal(admin.Id, audit.PerformedByUserId);
        Assert.Equal(admin.Email, audit.PerformedByEmail);
        Assert.Equal(createdUser.Id, audit.TargetUserId);
        Assert.Equal(email, audit.TargetUserEmail);
        Assert.Equal("User Created", audit.Action);
        Assert.Contains("Operator", audit.Details);
    }

    // --------------------------------------------------
    // 4. INVALID ROLE
    // --------------------------------------------------

    [Fact]
    public async Task CreatePost_InvalidRole_DoesNotCreateUser()
    {
        using var client = await CreateAdminClientAsync();

        var email = $"invalid.{Guid.NewGuid():N}@mtms.test";

        var form = new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["FullName"] = "Invalid Role User",
                ["Email"] = email,
                ["Password"] = "Test@12345!",
                ["Role"] = "SuperAdmin"
            });

        var response = await client.PostAsync(
            "/UserManagement/Create",
            form);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var user = await FindUserAsync(email);

        Assert.Null(user);
    }

    // --------------------------------------------------
    // 5. DUPLICATE EMAIL
    // --------------------------------------------------

    [Fact]
    public async Task CreatePost_DuplicateEmail_DoesNotCreateAnotherUser()
    {
        using var client = await CreateAdminClientAsync();

        var existingUser = await CreateTestUserAsync();

        var form = new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["FullName"] = "Duplicate User",
                ["Email"] = existingUser.Email!,
                ["Password"] = "Test@12345!",
                ["Role"] = "Operator"
            });

        var response = await client.PostAsync(
            "/UserManagement/Create",
            form);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var logs = await GetAuditLogsAsync(existingUser.Id);

        Assert.Empty(logs);
    }

    // --------------------------------------------------
    // 6. DEACTIVATE ACTIVE USER
    // --------------------------------------------------

    [Fact]
    public async Task Deactivate_ActiveOperator_DeactivatesAndCreatesAuditLog()
    {
        using var client = await CreateAdminClientAsync();

        var admin = await GetAdminAsync();
        var target = await CreateTestUserAsync();

        var response = await client.PostAsync(
            $"/UserManagement/Deactivate/{target.Id}",
            new FormUrlEncodedContent(
                new Dictionary<string, string>()));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

        using var scope = _fixture.Factory.Services.CreateScope();

        var userManager =
            scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        var updatedUser =
            await userManager.FindByIdAsync(target.Id);

        Assert.NotNull(updatedUser);
        Assert.False(updatedUser.IsActive);

        var logs = await GetAuditLogsAsync(target.Id);

        var audit = Assert.Single(logs);

        Assert.Equal(admin.Id, audit.PerformedByUserId);
        Assert.Equal("User Deactivated", audit.Action);
        Assert.Equal(target.Email, audit.TargetUserEmail);
    }

    // --------------------------------------------------
    // 7. DEACTIVATE ALREADY INACTIVE USER
    // --------------------------------------------------

    [Fact]
    public async Task Deactivate_AlreadyInactiveUser_DoesNotCreateAuditLog()
    {
        using var client = await CreateAdminClientAsync();

        var target = await CreateTestUserAsync();

        await SetUserActiveAsync(target.Id, false);

        var response = await client.PostAsync(
            $"/UserManagement/Deactivate/{target.Id}",
            new FormUrlEncodedContent(
                new Dictionary<string, string>()));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

        var logs = await GetAuditLogsAsync(target.Id);

        Assert.Empty(logs);
    }

    // --------------------------------------------------
    // 8. PREVENT SELF DEACTIVATION
    // --------------------------------------------------

    [Fact]
    public async Task Deactivate_CurrentAdmin_DoesNotDeactivateAccount()
    {
        var admin = await GetAdminAsync();

        using var client = _fixture.CreateAuthenticatedClient(
            admin.Id,
            admin.Email!,
            "Admin");

        var response = await client.PostAsync(
            $"/UserManagement/Deactivate/{admin.Id}",
            new FormUrlEncodedContent(
                new Dictionary<string, string>()));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

        using var scope = _fixture.Factory.Services.CreateScope();

        var userManager =
            scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        var updatedAdmin =
            await userManager.FindByIdAsync(admin.Id);

        Assert.NotNull(updatedAdmin);
        Assert.True(updatedAdmin.IsActive);

        var logs = await GetAuditLogsAsync(admin.Id);

        Assert.Empty(logs);
    }

    // --------------------------------------------------
    // 9. DEACTIVATE NONEXISTENT USER
    // --------------------------------------------------

    [Fact]
    public async Task Deactivate_NonexistentUser_ReturnsNotFound()
    {
        using var client = await CreateAdminClientAsync();

        var response = await client.PostAsync(
            "/UserManagement/Deactivate/nonexistent-user-id",
            new FormUrlEncodedContent(
                new Dictionary<string, string>()));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    // --------------------------------------------------
    // 10. ACTIVATE INACTIVE USER
    // --------------------------------------------------

    [Fact]
    public async Task Activate_InactiveUser_ActivatesAndCreatesAuditLog()
    {
        using var client = await CreateAdminClientAsync();

        var admin = await GetAdminAsync();
        var target = await CreateTestUserAsync();

        // Use the same-context helper to avoid EF Core tracking conflicts.
        await SetUserActiveAsync(target.Id, false);

        var response = await client.PostAsync(
            $"/UserManagement/Activate/{target.Id}",
            new FormUrlEncodedContent(
                new Dictionary<string, string>()));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

        using var verificationScope =
            _fixture.Factory.Services.CreateScope();

        var verificationUserManager =
            verificationScope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        var updatedUser =
            await verificationUserManager.FindByIdAsync(target.Id);

        Assert.NotNull(updatedUser);
        Assert.True(updatedUser.IsActive);

        var logs = await GetAuditLogsAsync(target.Id);

        var audit = Assert.Single(logs);

        Assert.Equal(admin.Id, audit.PerformedByUserId);
        Assert.Equal("User Activated", audit.Action);
    }

    // --------------------------------------------------
    // 11. ACTIVATE ALREADY ACTIVE USER
    // --------------------------------------------------

    [Fact]
    public async Task Activate_AlreadyActiveUser_DoesNotCreateAuditLog()
    {
        using var client = await CreateAdminClientAsync();

        var target = await CreateTestUserAsync();

        var response = await client.PostAsync(
            $"/UserManagement/Activate/{target.Id}",
            new FormUrlEncodedContent(
                new Dictionary<string, string>()));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

        var logs = await GetAuditLogsAsync(target.Id);

        Assert.Empty(logs);
    }

    // --------------------------------------------------
    // 12. ACTIVATE NONEXISTENT USER
    // --------------------------------------------------

    [Fact]
    public async Task Activate_NonexistentUser_ReturnsNotFound()
    {
        using var client = await CreateAdminClientAsync();

        var response = await client.PostAsync(
            "/UserManagement/Activate/nonexistent-user-id",
            new FormUrlEncodedContent(
                new Dictionary<string, string>()));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    // --------------------------------------------------
    // 13. AUDIT LOG PAGE
    // --------------------------------------------------

    [Fact]
    public async Task AuditLogs_Admin_ReturnsSuccess()
    {
        using var client = await CreateAdminClientAsync();

        var response = await client.GetAsync(
            "/UserManagement/AuditLogs");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    // --------------------------------------------------
    // 14. OPERATOR AUTHORIZATION
    // --------------------------------------------------

    [Fact]
    public async Task Index_Operator_ReturnsForbidden()
    {
        var operatorUser = await CreateTestUserAsync();

        using var client = _fixture.CreateAuthenticatedClient(
            operatorUser.Id,
            operatorUser.Email!,
            "Operator");

        var response = await client.GetAsync(
            "/UserManagement/Index");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    // --------------------------------------------------
    // 15. UNAUTHENTICATED USER
    // --------------------------------------------------

    [Fact]
    public async Task Index_UnauthenticatedUser_IsRejected()
    {
        using var client = _fixture.Factory.CreateClient(
            new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
            {
                AllowAutoRedirect = false
            });

        var response = await client.GetAsync(
            "/UserManagement/Index");

        Assert.True(
            response.StatusCode == HttpStatusCode.Unauthorized ||
            response.StatusCode == HttpStatusCode.Redirect);
    }
}
