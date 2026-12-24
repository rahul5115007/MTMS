
using Microsoft.Playwright;
using Xunit;
using Xunit.Abstractions;

namespace MTMS.E2ETests.Tests;

public class LoginPageInspectionTests
{
    private readonly ITestOutputHelper _output;

    public LoginPageInspectionTests(ITestOutputHelper output)
    {
        _output = output;
    }

    [Fact]
    public async Task Inspect_MTMS_Login_Page()
    {
        using var playwright = await Playwright.CreateAsync();

        await using var browser = await playwright.Chromium.LaunchAsync(
            new BrowserTypeLaunchOptions
            {
                Headless = true
            });

        var page = await browser.NewPageAsync();

        var response = await page.GotoAsync("http://localhost:8080");

        Assert.NotNull(response);

        _output.WriteLine($"HTTP Status: {response.Status}");
        _output.WriteLine($"Page Title: {await page.TitleAsync()}");
        _output.WriteLine($"Current URL: {page.Url}");

        // Inspect input fields
        var inputs = page.Locator("input");
        var inputCount = await inputs.CountAsync();

        _output.WriteLine($"Total Input Fields: {inputCount}");

        for (int i = 0; i < inputCount; i++)
        {
            var input = inputs.Nth(i);

            _output.WriteLine(
                $"Input {i + 1}: " +
                $"Type={await input.GetAttributeAsync("type")}, " +
                $"Name={await input.GetAttributeAsync("name")}, " +
                $"ID={await input.GetAttributeAsync("id")}, " +
                $"Placeholder={await input.GetAttributeAsync("placeholder")}");
        }

        // Inspect buttons
        var buttons = page.Locator("button, input[type='submit']");
        var buttonCount = await buttons.CountAsync();

        _output.WriteLine($"Total Buttons: {buttonCount}");

        for (int i = 0; i < buttonCount; i++)
        {
            _output.WriteLine(
                $"Button {i + 1}: {await buttons.Nth(i).InnerTextAsync()}");
        }

        // Inspect labels
        var labels = page.Locator("label");
        var labelCount = await labels.CountAsync();

        _output.WriteLine($"Total Labels: {labelCount}");

        for (int i = 0; i < labelCount; i++)
        {
            _output.WriteLine(
                $"Label {i + 1}: {await labels.Nth(i).InnerTextAsync()}");
        }
    }
}
