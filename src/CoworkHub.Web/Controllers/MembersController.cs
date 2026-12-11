using CoworkHub.Core.Exceptions;
using CoworkHub.Core.Models;
using CoworkHub.Core.Services;
using Microsoft.AspNetCore.Mvc;

namespace CoworkHub.Web.Controllers;

public class MembersController : Controller
{
    private readonly MemberService _members;

    public MembersController(MemberService members) => _members = members;

    public async Task<IActionResult> Index() => View(await _members.GetAllAsync());

    public async Task<IActionResult> Details(int id)
    {
        var member = await _members.GetAsync(id);
        return member is null ? NotFound() : View(member);
    }

    public IActionResult Create() => View(new Member());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Member member)
    {
        if (!ModelState.IsValid) return View(member);
        try
        {
            await _members.CreateAsync(member);
            TempData["Success"] = $"Учасника «{member.FullName}» зареєстровано";
            return RedirectToAction(nameof(Index));
        }
        catch (BusinessRuleException ex)
        {
            ModelState.AddModelError(ex.Field, ex.Message);
            return View(member);
        }
    }

    public async Task<IActionResult> Edit(int id)
    {
        var member = await _members.GetAsync(id);
        return member is null ? NotFound() : View(member);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Member member)
    {
        member.Id = id;
        if (!ModelState.IsValid) return View(member);
        try
        {
            await _members.UpdateAsync(member);
            TempData["Success"] = "Дані учасника оновлено";
            return RedirectToAction(nameof(Details), new { id });
        }
        catch (BusinessRuleException ex)
        {
            ModelState.AddModelError(ex.Field, ex.Message);
            return View(member);
        }
        catch (EntityNotFoundException)
        {
            return NotFound();
        }
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        try
        {
            await _members.DeleteAsync(id);
            TempData["Success"] = "Учасника видалено";
            return RedirectToAction(nameof(Index));
        }
        catch (BusinessRuleException ex)
        {
            TempData["Error"] = ex.Message;
            return RedirectToAction(nameof(Details), new { id });
        }
        catch (EntityNotFoundException)
        {
            return NotFound();
        }
    }
}
