using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MTMS.Application.Interfaces;

namespace MTMS.Web.Controllers;

[Authorize(Roles = "Admin,Operator")]
public class TokenManagementController : Controller
{
    private const int DefaultPageSize = 20;

    private readonly ITokenManagementService _tokenManagementService;

    public TokenManagementController(
        ITokenManagementService tokenManagementService)
    {
        _tokenManagementService = tokenManagementService;
    }

    public async Task<IActionResult> Index(
        string? searchTerm,
        int page = 1,
        CancellationToken cancellationToken = default)
    {
        if (page < 1)
            page = 1;

        const int pageSize = DefaultPageSize;

        var tokens = string.IsNullOrWhiteSpace(searchTerm)
            ? await _tokenManagementService.GetAllTokensAsync(
                page,
                pageSize,
                cancellationToken)
            : await _tokenManagementService.SearchTokensAsync(
                searchTerm,
                page,
                pageSize,
                cancellationToken);

        ViewBag.SearchTerm = searchTerm;
        ViewBag.CurrentPage = page;
        ViewBag.PageSize = pageSize;
        ViewBag.HasPreviousPage = page > 1;
        ViewBag.HasNextPage = tokens.Count == pageSize;

        return View(tokens);
    }

    public async Task<IActionResult> Details(
        string tokenNumber,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(tokenNumber))
            return NotFound();

        var token = await _tokenManagementService
            .GetTokenByNumberAsync(tokenNumber, cancellationToken);

        if (token == null)
            return NotFound();

        return View(token);
    }
}