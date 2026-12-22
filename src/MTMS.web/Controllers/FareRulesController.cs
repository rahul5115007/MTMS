
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using MTMS.Application.Interfaces;
using MTMS.Domain.Entities;

namespace MTMS.Web.Controllers;

[Authorize(Roles = "Admin")]
public class FareRulesController : Controller
{
    private readonly IFareRuleService _fareRuleService;
    private readonly IFarePolicyService _farePolicyService;

    public FareRulesController(
        IFareRuleService fareRuleService,
        IFarePolicyService farePolicyService)
    {
        _fareRuleService = fareRuleService;
        _farePolicyService = farePolicyService;
    }

    public async Task<IActionResult> Index(int policyId)
    {
        var policy = await _farePolicyService
            .GetPolicyByIdAsync(policyId);

        if (policy == null)
            return NotFound();

        ViewBag.PolicyName = policy.PolicyName;
        ViewBag.PolicyId = policyId;

        var rules = await _fareRuleService
            .GetRulesByPolicyAsync(policyId);

        return View(rules);
    }

    public async Task<IActionResult> Create(int policyId)
    {
        var policy = await _farePolicyService
            .GetPolicyByIdAsync(policyId);

        if (policy == null)
            return NotFound();

        ViewBag.PolicyName = policy.PolicyName;

        var rule = new FareRule
        {
            FarePolicyId = policyId,
            IsActive = true
        };

        return View(rule);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(FareRule rule)
    {
        if (!ModelState.IsValid)
        {
            var policy = await _farePolicyService
                .GetPolicyByIdAsync(rule.FarePolicyId);

            ViewBag.PolicyName = policy?.PolicyName;
            return View(rule);
        }

        try
        {
            await _fareRuleService.AddRuleAsync(rule);

            return RedirectToAction(
                nameof(Index),
                new { policyId = rule.FarePolicyId });
        }
        catch (InvalidOperationException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);

            var policy = await _farePolicyService
                .GetPolicyByIdAsync(rule.FarePolicyId);

            ViewBag.PolicyName = policy?.PolicyName;

            return View(rule);
        }
    }

    public async Task<IActionResult> Edit(int id)
    {
        var rule = await _fareRuleService.GetRuleByIdAsync(id);

        if (rule == null)
            return NotFound();

        var policy = await _farePolicyService
            .GetPolicyByIdAsync(rule.FarePolicyId);

        ViewBag.PolicyName = policy?.PolicyName;

        return View(rule);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(FareRule rule)
    {
        if (!ModelState.IsValid)
        {
            var policy = await _farePolicyService
                .GetPolicyByIdAsync(rule.FarePolicyId);

            ViewBag.PolicyName = policy?.PolicyName;
            return View(rule);
        }

        try
        {
            await _fareRuleService.UpdateRuleAsync(rule);

            return RedirectToAction(
                nameof(Index),
                new { policyId = rule.FarePolicyId });
        }
        catch (InvalidOperationException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);

            var policy = await _farePolicyService
                .GetPolicyByIdAsync(rule.FarePolicyId);

            ViewBag.PolicyName = policy?.PolicyName;

            return View(rule);
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, int policyId)
    {
        try
        {
            await _fareRuleService.DeleteRuleAsync(id);
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }

        return RedirectToAction(
            nameof(Index),
            new { policyId });
    }
}
