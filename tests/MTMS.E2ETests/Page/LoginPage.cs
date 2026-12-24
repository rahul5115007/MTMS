
using Microsoft.Playwright;

namespace MTMS.E2ETests.Pages;

public class LoginPage
{
    private readonly IPage _page;

    public LoginPage(IPage page)
    {
        _page = page;
    }

    // Locators
    private ILocator EmailInput =>
        _page.Locator("#Email");

    private ILocator PasswordInput =>
        _page.Locator("#Password");

    private ILocator RememberMeCheckbox =>
        _page.Locator("#RememberMe");

    private ILocator LoginButton =>
        _page.Locator("button[type='submit']");

    // Page actions
    public async Task NavigateAsync()
    {
        await _page.GotoAsync("http://localhost:8080/Account/Login");
    }

    public async Task EnterEmailAsync(string email)
    {
        await EmailInput.FillAsync(email);
    }

    public async Task EnterPasswordAsync(string password)
    {
        await PasswordInput.FillAsync(password);
    }

    public async Task SetRememberMeAsync(bool rememberMe)
    {
        if (rememberMe)
        {
            await RememberMeCheckbox.CheckAsync();
        }
        else
        {
            await RememberMeCheckbox.UncheckAsync();
        }
    }

    public async Task ClickLoginAsync()
    {
        await LoginButton.ClickAsync();
    }

    public async Task LoginAsync(
        string email,
        string password,
        bool rememberMe = false)
    {
        await EnterEmailAsync(email);
        await EnterPasswordAsync(password);
        await SetRememberMeAsync(rememberMe);
        await ClickLoginAsync();
    }

    // Page information
    public string CurrentUrl => _page.Url;

    public async Task<string> GetPageTitleAsync()
    {
        return await _page.TitleAsync();
    }
}
