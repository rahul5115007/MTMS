
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MTMS.Application.Interfaces;

namespace MTMS.Web.Controllers;

[Authorize(Roles = "Admin,Operator")]
public class TokenManagementController : Controller
{
    private readonly ITokenManagementService _tokenManagementService;

    public TokenManagementController(
        ITokenManagementService tokenManagementService)
    {
        _tokenManagementService = tokenManagementService;
    }

    public async Task<IActionResult> Index(string? searchTerm)
    {
        var tokens = string.IsNullOrWhiteSpace(searchTerm)
            ? await _tokenManagementService.GetAllTokensAsync()
            : await _tokenManagementService.SearchTokensAsync(searchTerm);

        ViewBag.SearchTerm = searchTerm;

        return View(tokens);
    }

    public async Task<IActionResult> Details(string tokenNumber)
    {
        if (string.IsNullOrWhiteSpace(tokenNumber))
            return NotFound();

        var token = await _tokenManagementService
            .GetTokenByNumberAsync(tokenNumber);

        if (token == null)
            return NotFound();

        return View(token);
    }
}
