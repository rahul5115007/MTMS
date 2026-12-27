
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using MTMS.Domain.Entities;
using MTMS.Infrastructure.Data;
using MTMS.Infrastructure.Identity;
using MTMS.IntegrationTests.Fixtures;

namespace MTMS.IntegrationTests.MetroLines;

public class MetroLinesApiIntegrationTests
    : IClassFixture<MTMSApiTestFixture>
{
    private readonly MTMSApiTestFixture _fixture;

    private const string TestPassword = "Api@Test123!";

    public MetroLinesApiIntegrationTests(MTMSApiTestFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task GetAllMetroLines_WithAdminToken_ReturnsMetroLines()
    {
        var line = await CreateMetroLineRecordAsync();
        var token = await CreateUserAndGetAccessTokenAsync("Admin");

        using var response = await SendAsync(
            HttpMethod.Get, "/api/v1/metro-lines", token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var document = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync());

        Assert.Contains(
            document.RootElement.EnumerateArray(),
            item => item.GetProperty("id").GetInt32() == line.Id);
    }

    [Fact]
    public async Task GetMetroLineById_WithExistingId_ReturnsMetroLine()
    {
        var line = await CreateMetroLineRecordAsync();
        var token = await CreateUserAndGetAccessTokenAsync("Admin");

        using var response = await SendAsync(
            HttpMethod.Get, $"/api/v1/metro-lines/{line.Id}", token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var document = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync());

        Assert.Equal(line.Id,
            document.RootElement.GetProperty("id").GetInt32());

        Assert.Equal(line.LineCode,
            document.RootElement.GetProperty("lineCode").GetString());
    }

    [Fact]
    public async Task GetMetroLineById_WithUnknownId_ReturnsNotFound()
    {
        var token = await CreateUserAndGetAccessTokenAsync("Admin");

        using var response = await SendAsync(
            HttpMethod.Get, "/api/v1/metro-lines/2147483647", token);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task SearchMetroLines_WithMatchingSearchTerm_ReturnsResults()
    {
        var line = await CreateMetroLineRecordAsync();
        var token = await CreateUserAndGetAccessTokenAsync("Admin");

        using var response = await SendAsync(
            HttpMethod.Get,
            $"/api/v1/metro-lines?search={Uri.EscapeDataString(line.LineCode)}",
            token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var document = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync());

        Assert.Contains(
            document.RootElement.EnumerateArray(),
            item => item.GetProperty("id").GetInt32() == line.Id);
    }

    [Fact]
    public async Task CreateMetroLine_WithValidRequest_ReturnsCreated()
    {
        var token = await CreateUserAndGetAccessTokenAsync("Admin");
        var lineCode = NewLineCode();
        var lineName = $"API Created Line {Guid.NewGuid():N}";

        using var response = await SendAsync(
            HttpMethod.Post,
            "/api/v1/metro-lines",
            token,
            new { lineCode, lineName });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        using var document = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync());

        Assert.Equal(lineCode,
            document.RootElement.GetProperty("lineCode").GetString());

        Assert.Equal(lineName,
            document.RootElement.GetProperty("lineName").GetString());

        Assert.True(
            document.RootElement.GetProperty("id").GetInt32() > 0);
    }

    [Fact]
    public async Task CreateMetroLine_WithDuplicateCode_ReturnsConflict()
    {
        var line = await CreateMetroLineRecordAsync();
        var token = await CreateUserAndGetAccessTokenAsync("Admin");

        using var response = await SendAsync(
            HttpMethod.Post,
            "/api/v1/metro-lines",
            token,
            new
            {
                lineCode = line.LineCode,
                lineName = "Duplicate Test Line"
            });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task CreateMetroLine_WithInvalidRequest_ReturnsBadRequest()
    {
        var token = await CreateUserAndGetAccessTokenAsync("Admin");

        using var response = await SendAsync(
            HttpMethod.Post,
            "/api/v1/metro-lines",
            token,
            new { lineCode = "", lineName = "" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task UpdateMetroLine_WithValidRequest_ReturnsUpdatedLine()
    {
        var line = await CreateMetroLineRecordAsync();
        var token = await CreateUserAndGetAccessTokenAsync("Admin");

        var updatedCode = NewLineCode();
        var updatedName = $"Updated Line {Guid.NewGuid():N}";

        using var response = await SendAsync(
            HttpMethod.Put,
            $"/api/v1/metro-lines/{line.Id}",
            token,
            new
            {
                lineCode = updatedCode,
                lineName = updatedName,
                isActive = true
            });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var scope = _fixture.Factory.Services.CreateScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<MTMSDbContext>();

        var updatedLine = await dbContext.MetroLines
            .AsNoTracking()
            .SingleAsync(l => l.Id == line.Id);

        Assert.Equal(updatedCode, updatedLine.LineCode);
        Assert.Equal(updatedName, updatedLine.LineName);
    }

    [Fact]
    public async Task UpdateMetroLine_WithUnknownId_ReturnsNotFound()
    {
        var token = await CreateUserAndGetAccessTokenAsync("Admin");

        using var response = await SendAsync(
            HttpMethod.Put,
            "/api/v1/metro-lines/2147483647",
            token,
            new
            {
                lineCode = NewLineCode(),
                lineName = "Unknown Line",
                isActive = true
            });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task UpdateMetroLine_WithDuplicateCode_ReturnsConflict()
    {
        var firstLine = await CreateMetroLineRecordAsync();
        var secondLine = await CreateMetroLineRecordAsync();

        var token = await CreateUserAndGetAccessTokenAsync("Admin");

        using var response = await SendAsync(
            HttpMethod.Put,
            $"/api/v1/metro-lines/{firstLine.Id}",
            token,
            new
            {
                lineCode = secondLine.LineCode,
                lineName = firstLine.LineName,
                isActive = true
            });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task DeactivateMetroLine_WithExistingId_ReturnsNoContent()
    {
        var line = await CreateMetroLineRecordAsync();
        var token = await CreateUserAndGetAccessTokenAsync("Admin");

        using var response = await SendAsync(
            HttpMethod.Delete,
            $"/api/v1/metro-lines/{line.Id}",
            token);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        using var scope = _fixture.Factory.Services.CreateScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<MTMSDbContext>();

        var deactivatedLine = await dbContext.MetroLines
            .AsNoTracking()
            .SingleAsync(l => l.Id == line.Id);

        Assert.False(deactivatedLine.IsActive);
    }

    [Fact]
    public async Task DeactivateMetroLine_WithUnknownId_ReturnsNotFound()
    {
        var token = await CreateUserAndGetAccessTokenAsync("Admin");

        using var response = await SendAsync(
            HttpMethod.Delete,
            "/api/v1/metro-lines/2147483647",
            token);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetAllMetroLines_WithoutToken_ReturnsUnauthorized()
    {
        using var response = await SendAsync(
            HttpMethod.Get, "/api/v1/metro-lines");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetAllMetroLines_WithOperatorToken_ReturnsOk()
    {
        var token = await CreateUserAndGetAccessTokenAsync("Operator");

        using var response = await SendAsync(
            HttpMethod.Get, "/api/v1/metro-lines", token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task CreateMetroLine_WithOperatorToken_ReturnsForbidden()
    {
        var token = await CreateUserAndGetAccessTokenAsync("Operator");

        using var response = await SendAsync(
            HttpMethod.Post,
            "/api/v1/metro-lines",
            token,
            new
            {
                lineCode = NewLineCode(),
                lineName = "Operator Restricted Line"
            });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task UpdateMetroLine_WithOperatorToken_ReturnsForbidden()
    {
        var line = await CreateMetroLineRecordAsync();
        var token = await CreateUserAndGetAccessTokenAsync("Operator");

        using var response = await SendAsync(
            HttpMethod.Put,
            $"/api/v1/metro-lines/{line.Id}",
            token,
            new
            {
                lineCode = NewLineCode(),
                lineName = "Operator Restricted Line",
                isActive = true
            });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task DeactivateMetroLine_WithOperatorToken_ReturnsForbidden()
    {
        var line = await CreateMetroLineRecordAsync();
        var token = await CreateUserAndGetAccessTokenAsync("Operator");

        using var response = await SendAsync(
            HttpMethod.Delete,
            $"/api/v1/metro-lines/{line.Id}",
            token);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    private async Task<MetroLine> CreateMetroLineRecordAsync()
    {
        using var scope = _fixture.Factory.Services.CreateScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<MTMSDbContext>();

        var line = new MetroLine
        {
            LineCode = NewLineCode(),
            LineName = $"API Test Line {Guid.NewGuid():N}",
            IsActive = true
        };

        dbContext.MetroLines.Add(line);
        await dbContext.SaveChangesAsync();

        return line;
    }

    private async Task<string> CreateUserAndGetAccessTokenAsync(string role)
    {
        using var scope = _fixture.Factory.Services.CreateScope();

        var userManager = scope.ServiceProvider
            .GetRequiredService<UserManager<ApplicationUser>>();

        var roleManager = scope.ServiceProvider
            .GetRequiredService<RoleManager<IdentityRole>>();

        if (!await roleManager.RoleExistsAsync(role))
        {
            var roleResult = await roleManager.CreateAsync(
                new IdentityRole(role));

            Assert.True(
                roleResult.Succeeded,
                string.Join("; ", roleResult.Errors.Select(
                    error => error.Description)));
        }

        var email = $"metrolines-{Guid.NewGuid():N}@mtms.test";

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            FullName = "Metro Lines API Test User",
            IsActive = true
        };

        var createResult = await userManager.CreateAsync(user, TestPassword);

        Assert.True(
            createResult.Succeeded,
            string.Join("; ", createResult.Errors.Select(
                error => error.Description)));

        var roleAssignment = await userManager.AddToRoleAsync(user, role);

        Assert.True(
            roleAssignment.Succeeded,
            string.Join("; ", roleAssignment.Errors.Select(
                error => error.Description)));

        using var response = await _fixture.Client.PostAsJsonAsync(
            "/api/v1/auth/login",
            new { email, password = TestPassword });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var document = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync());

        return document.RootElement
            .GetProperty("accessToken")
            .GetString()!;
    }

    private async Task<HttpResponseMessage> SendAsync(
        HttpMethod method,
        string url,
        string? accessToken = null,
        object? body = null)
    {
        using var request = new HttpRequestMessage(method, url);

        if (!string.IsNullOrWhiteSpace(accessToken))
        {
            request.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", accessToken);
        }

        if (body != null)
        {
            request.Content = JsonContent.Create(body);
        }

        return await _fixture.Client.SendAsync(request);
    }

    private static string NewLineCode()
    {
        return $"T{Guid.NewGuid():N}"[..10].ToUpperInvariant();
    }
}
