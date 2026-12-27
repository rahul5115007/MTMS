
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using MTMS.Infrastructure.Data;
using MTMS.Infrastructure.Identity;
using MTMS.IntegrationTests.Fixtures;

using HolidayCalendarEntity = MTMS.Domain.Entities.HolidayCalendar;

using Xunit;

namespace MTMS.IntegrationTests.HolidayCalendar;

public class HolidayCalendarApiIntegrationTests
    : IClassFixture<MTMSApiTestFixture>
{
    private readonly MTMSApiTestFixture _fixture;

    private const string BaseUrl = "/api/v1/holidays";
    private const string TestPassword = "Api@Test123!";

    public HolidayCalendarApiIntegrationTests(MTMSApiTestFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task GetAllHolidays_ReturnsOk()
    {
        var token = await CreateUserAndGetAccessTokenAsync("Admin");

        var response = await SendAsync(
            HttpMethod.Get,
            BaseUrl,
            token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task GetHolidayById_WithExistingHoliday_ReturnsOk()
    {
        var holiday = await CreateHolidayRecordAsync();
        var token = await CreateUserAndGetAccessTokenAsync("Admin");

        var response = await SendAsync(
            HttpMethod.Get,
            $"{BaseUrl}/{holiday.Id}",
            token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task GetHolidayById_WithUnknownId_ReturnsNotFound()
    {
        var token = await CreateUserAndGetAccessTokenAsync("Admin");

        var response = await SendAsync(
            HttpMethod.Get,
            $"{BaseUrl}/999999",
            token);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task CreateHoliday_WithValidData_ReturnsCreated()
    {
        var token = await CreateUserAndGetAccessTokenAsync("Admin");
        var holidayDate = await GetUnusedHolidayDateAsync();

        var request = new
        {
            HolidayName = $"New Integration Holiday {Guid.NewGuid():N}",
            HolidayDate = holidayDate,
            HolidayType = "National",
            IsActive = true
        };

        var response = await SendAsync(
            HttpMethod.Post,
            BaseUrl,
            token,
            request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task CreateHoliday_WithDuplicateDate_ReturnsConflict()
    {
        var holiday = await CreateHolidayRecordAsync();
        var token = await CreateUserAndGetAccessTokenAsync("Admin");

        var request = new
        {
            HolidayName = "Duplicate Holiday",
            HolidayDate = holiday.HolidayDate,
            HolidayType = "National",
            IsActive = true
        };

        var response = await SendAsync(
            HttpMethod.Post,
            BaseUrl,
            token,
            request);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task CreateHoliday_WithMissingName_ReturnsBadRequest()
    {
        var token = await CreateUserAndGetAccessTokenAsync("Admin");
        var holidayDate = await GetUnusedHolidayDateAsync();

        var request = new
        {
            HolidayName = "",
            HolidayDate = holidayDate,
            HolidayType = "National",
            IsActive = true
        };

        var response = await SendAsync(
            HttpMethod.Post,
            BaseUrl,
            token,
            request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task UpdateHoliday_WithValidData_ReturnsNoContent()
    {
        var holiday = await CreateHolidayRecordAsync();
        var token = await CreateUserAndGetAccessTokenAsync("Admin");
        var holidayDate = await GetUnusedHolidayDateAsync();

        var request = new
        {
            HolidayName = "Updated Integration Holiday",
            HolidayDate = holidayDate,
            HolidayType = "Regional",
            IsActive = true
        };

        var response = await SendAsync(
            HttpMethod.Put,
            $"{BaseUrl}/{holiday.Id}",
            token,
            request);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task UpdateHoliday_WithDuplicateDate_ReturnsConflict()
    {
        var holiday1 = await CreateHolidayRecordAsync();
        var holiday2 = await CreateHolidayRecordAsync();

        var token = await CreateUserAndGetAccessTokenAsync("Admin");

        var request = new
        {
            HolidayName = "Updated Holiday",
            HolidayDate = holiday2.HolidayDate,
            HolidayType = "National",
            IsActive = true
        };

        var response = await SendAsync(
            HttpMethod.Put,
            $"{BaseUrl}/{holiday1.Id}",
            token,
            request);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task UpdateHoliday_WithUnknownId_ReturnsNotFound()
    {
        var token = await CreateUserAndGetAccessTokenAsync("Admin");
        var holidayDate = await GetUnusedHolidayDateAsync();

        var request = new
        {
            HolidayName = "Unknown Holiday",
            HolidayDate = holidayDate,
            HolidayType = "National",
            IsActive = true
        };

        var response = await SendAsync(
            HttpMethod.Put,
            $"{BaseUrl}/999999",
            token,
            request);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task DeactivateHoliday_WithExistingHoliday_ReturnsNoContent()
    {
        var holiday = await CreateHolidayRecordAsync();
        var token = await CreateUserAndGetAccessTokenAsync("Admin");

        var response = await SendAsync(
            HttpMethod.Delete,
            $"{BaseUrl}/{holiday.Id}",
            token);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        using var scope = _fixture.Factory.Services.CreateScope();

        var db = scope.ServiceProvider.GetRequiredService<MTMSDbContext>();

        var updatedHoliday = await db.HolidayCalendars
            .AsNoTracking()
            .FirstOrDefaultAsync(h => h.Id == holiday.Id);

        Assert.NotNull(updatedHoliday);
        Assert.False(updatedHoliday.IsActive);
    }

    [Fact]
    public async Task DeactivateHoliday_WithUnknownId_ReturnsNotFound()
    {
        var token = await CreateUserAndGetAccessTokenAsync("Admin");

        var response = await SendAsync(
            HttpMethod.Delete,
            $"{BaseUrl}/999999",
            token);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetHolidays_WithoutToken_ReturnsUnauthorized()
    {
        var response = await SendAsync(
            HttpMethod.Get,
            BaseUrl);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Operator_CanReadHolidays()
    {
        var token = await CreateUserAndGetAccessTokenAsync("Operator");

        var response = await SendAsync(
            HttpMethod.Get,
            BaseUrl,
            token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Operator_CannotCreateHoliday()
    {
        var token = await CreateUserAndGetAccessTokenAsync("Operator");
        var holidayDate = await GetUnusedHolidayDateAsync();

        var request = new
        {
            HolidayName = "Operator Holiday",
            HolidayDate = holidayDate,
            HolidayType = "National",
            IsActive = true
        };

        var response = await SendAsync(
            HttpMethod.Post,
            BaseUrl,
            token,
            request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Operator_CannotUpdateHoliday()
    {
        var holiday = await CreateHolidayRecordAsync();
        var token = await CreateUserAndGetAccessTokenAsync("Operator");
        var holidayDate = await GetUnusedHolidayDateAsync();

        var request = new
        {
            HolidayName = "Operator Updated Holiday",
            HolidayDate = holidayDate,
            HolidayType = "Regional",
            IsActive = true
        };

        var response = await SendAsync(
            HttpMethod.Put,
            $"{BaseUrl}/{holiday.Id}",
            token,
            request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Operator_CannotDeactivateHoliday()
    {
        var holiday = await CreateHolidayRecordAsync();
        var token = await CreateUserAndGetAccessTokenAsync("Operator");

        var response = await SendAsync(
            HttpMethod.Delete,
            $"{BaseUrl}/{holiday.Id}",
            token);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    // -------------------------------------------------------
    // Helper methods
    // -------------------------------------------------------

    private async Task<HolidayCalendarEntity> CreateHolidayRecordAsync()
    {
        using var scope = _fixture.Factory.Services.CreateScope();

        var db = scope.ServiceProvider.GetRequiredService<MTMSDbContext>();

        var holidayDate = await GetUnusedHolidayDateAsync();

        var holiday = new HolidayCalendarEntity
        {
            HolidayName = $"Integration Holiday {Guid.NewGuid():N}",
            HolidayDate = holidayDate,
            HolidayType = "National",
            IsActive = true
        };

        db.HolidayCalendars.Add(holiday);

        await db.SaveChangesAsync();

        return holiday;
    }

    private async Task<DateTime> GetUnusedHolidayDateAsync()
    {
        using var scope = _fixture.Factory.Services.CreateScope();

        var db = scope.ServiceProvider.GetRequiredService<MTMSDbContext>();

        var holidayDate = new DateTime(2051, 1, 1);

        while (await db.HolidayCalendars.AnyAsync(
            h => h.HolidayDate.Date == holidayDate.Date))
        {
            holidayDate = holidayDate.AddDays(1);
        }

        return holidayDate;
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
                string.Join(", ", roleResult.Errors.Select(e => e.Description)));
        }

        var email = $"holiday-{Guid.NewGuid():N}@example.com";

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FullName = "Holiday API Test User",
            EmailConfirmed = true,
            IsActive = true
        };

        var createResult = await userManager.CreateAsync(
            user,
            TestPassword);

        Assert.True(
            createResult.Succeeded,
            string.Join(", ", createResult.Errors.Select(e => e.Description)));

        var addRoleResult = await userManager.AddToRoleAsync(user, role);

        Assert.True(
            addRoleResult.Succeeded,
            string.Join(", ", addRoleResult.Errors.Select(e => e.Description)));

        var loginResponse = await _fixture.Client.PostAsJsonAsync(
            "/api/v1/auth/login",
            new
            {
                Email = email,
                Password = TestPassword
            });

        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);

        var loginContent = await loginResponse.Content.ReadAsStringAsync();

        using var document = JsonDocument.Parse(loginContent);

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
}
