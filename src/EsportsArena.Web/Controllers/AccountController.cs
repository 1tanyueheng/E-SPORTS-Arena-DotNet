using System.Security.Claims;
using EsportsArena.Shared;
using EsportsArena.Web.Data;
using EsportsArena.Web.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EsportsArena.Web.Controllers;

public class AccountController : Controller
{
    private readonly AppDbContext _db;

    public AccountController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        ViewBag.ReturnUrl = returnUrl;
        return View(new LoginRequestDto());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginRequestDto model, string? returnUrl = null)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.ReturnUrl = returnUrl;
            return View(model);
        }

        var id = model.Identifier.Trim();
        var player = await _db.Players
            .Include(p => p.Team)
            .FirstOrDefaultAsync(p =>
                (p.Email == id || p.InGameName == id) &&
                p.Password == model.Password);

        if (player == null)
        {
            ModelState.AddModelError(string.Empty, "Invalid Email/IGN or password.");
            ViewBag.ReturnUrl = returnUrl;
            return View(model);
        }

        if (!player.IsActive)
        {
            ModelState.AddModelError(string.Empty, "This player account is currently inactive.");
            return View(model);
        }

        await SignInPlayerAsync(player);
        TempData["Success"] = $"Welcome back, {player.InGameName} ({player.Role})!";

        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return Redirect(returnUrl);
        }

        return RedirectToAction("Index", "Home");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> QuickDemoLogin(UserRole role)
    {
        var player = await _db.Players
            .Include(p => p.Team)
            .OrderBy(p => p.Id)
            .FirstOrDefaultAsync(p => p.Role == role && p.IsActive);

        if (player == null)
        {
            TempData["Error"] = $"No active account found for role {role}.";
            return RedirectToAction(nameof(Login));
        }

        await SignInPlayerAsync(player);
        TempData["Success"] = $"Signed in as {player.InGameName} ({player.Role} Demo Mode).";
        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult Register()
    {
        return View(new RegisterRequestDto());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterRequestDto model)
    {
        if (await _db.Players.AnyAsync(p => p.Email == model.Email))
        {
            ModelState.AddModelError(nameof(RegisterRequestDto.Email), "Email is already registered.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var player = new Player
        {
            FullName = model.FullName.Trim(),
            InGameName = model.InGameName.Trim(),
            Email = model.Email.Trim(),
            PrimaryGame = model.PrimaryGame.Trim(),
            Password = model.Password,
            Role = model.Role == UserRole.Organizer ? UserRole.Player : model.Role,
            RankTier = "Unranked",
            InGameRole = "Flex",
            IsActive = true
        };

        _db.Players.Add(player);
        await _db.SaveChangesAsync();

        await SignInPlayerAsync(player);
        TempData["Success"] = $"Account created! Signed in as {player.InGameName} ({player.Role}).";
        return RedirectToAction("Index", "Home");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        TempData["Success"] = "You have been signed out.";
        return RedirectToAction(nameof(Login));
    }

    public IActionResult AccessDenied()
    {
        return View();
    }

    private async Task SignInPlayerAsync(Player player)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, player.Id.ToString()),
            new(ClaimTypes.Name, player.InGameName),
            new(ClaimTypes.Email, player.Email),
            new(ClaimTypes.Role, player.Role.ToString()),
            new("FullName", player.FullName),
            new("TeamId", player.TeamId?.ToString() ?? "")
        };

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var principal = new ClaimsPrincipal(identity);

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            principal,
            new AuthenticationProperties { IsPersistent = true });
    }
}
