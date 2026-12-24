
using Microsoft.Playwright;
using MTMS.E2ETests.Configuration;
using MTMS.E2ETests.Pages;
using Xunit;

namespace MTMS.E2ETests.Tests;

public class LoginTests
{
    [Fact]
    public async Task Admin_Should_Login_Successfully()
    {
        // Load credentials from .NET User Secrets
        var settings = TestSettings.Load();

        var email = settings["E2E:AdminEmail"];
        var password = settings["E2E:AdminPassword"];

        Assert.False(string.IsNullOrWhiteSpace(email),
            "E2E Admin email is missing from User Secrets.");

        Assert.False(string.IsNullOrWhiteSpace(password),
            "E2E Admin password is missing from User Secrets.");

        // Start Playwright
        using var playwright = await Playwright.CreateAsync();

        await using var browser = await playwright.Chromium.LaunchAsync(
            new BrowserTypeLaunchOptions
            {
                Headless = true
            });

        var page = await browser.NewPageAsync();

        // Create Login Page object
        var loginPage = new LoginPage(page);

        // Open login page
        await loginPage.NavigateAsync();

        // Enter credentials and login
        await loginPage.LoginAsync(email!, password!);

        // Verify login redirects away from login page
        await page.WaitForURLAsync(
            url => !url.Contains("/Account/Login"),
            new PageWaitForURLOptions
            {
                Timeout = 15000
            });

        Assert.DoesNotContain(
            "/Account/Login",
            loginPage.CurrentUrl,
            StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Admin_Should_Not_Login_With_Invalid_Password()
    {
        using var playwright = await Playwright.CreateAsync();

        await using var browser = await playwright.Chromium.LaunchAsync(
            new BrowserTypeLaunchOptions
            {
                Headless = true
            });

        var page = await browser.NewPageAsync();

        var loginPage = new LoginPage(page);

        await loginPage.NavigateAsync();

        await loginPage.LoginAsync(
            "e2e.admin@mtms.local",
            "WrongPassword123!");

        // Verify that the user remains on the login page.
        await page.WaitForURLAsync(
            url => url.Contains("/Account/Login"),
            new PageWaitForURLOptions
            {
                Timeout = 10000
            });

        Assert.Contains(
            "/Account/Login",
            loginPage.CurrentUrl,
            StringComparison.OrdinalIgnoreCase);

        // Locate the ModelOnly validation error.
        var errorMessage = page.Locator(
            "[data-valmsg-summary='true'] li");

        await errorMessage.WaitForAsync(
            new LocatorWaitForOptions
            {
                State = WaitForSelectorState.Visible,
                Timeout = 10000
            });

        // Verify that an error message is displayed.
        var errorText = await errorMessage.InnerTextAsync();

        Assert.False(
            string.IsNullOrWhiteSpace(errorText),
            "Login error message should be displayed.");
    }


}
