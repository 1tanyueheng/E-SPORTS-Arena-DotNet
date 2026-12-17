using EsportsArena.Web.Data;
using EsportsArena.Web.Models;
using EsportsArena.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace EsportsArena.Web.Controllers;

[Authorize]
public class PlayersController : Controller
{
    private readonly AppDbContext _db;

    public PlayersController(AppDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index(string? search, string? game)
    {
        var query = _db.Players.Include(p => p.Team).AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(p =>
                p.FullName.Contains(search) ||
                p.InGameName.Contains(search) ||
                p.Email.Contains(search));
        }

        if (!string.IsNullOrWhiteSpace(game))
        {
            query = query.Where(p => p.PrimaryGame == game);
        }

        ViewBag.Search = search;
        ViewBag.SelectedGame = game;
        ViewBag.Games = await _db.Players.Select(p => p.PrimaryGame).Distinct().OrderBy(g => g).ToListAsync();

        var players = await query.OrderBy(p => p.InGameName).ToListAsync();
        return View(players);
    }

    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();
        var player = await _db.Players
            .AsSplitQuery()
            .Include(p => p.Team)
            .Include(p => p.Bookings).ThenInclude(b => b.GamingStation)
            .Include(p => p.GearLoans).ThenInclude(l => l.GearItem)
            .FirstOrDefaultAsync(p => p.Id == id);
        if (player == null) return NotFound();
        return View(player);
    }

    [Authorize(Roles = "Organizer")]
    public async Task<IActionResult> Create()
    {
        ViewBag.TeamId = new SelectList(await _db.Teams.OrderBy(t => t.Name).ToListAsync(), "Id", "Name");
        return View(new Player());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Organizer")]
    public async Task<IActionResult> Create(Player player)
    {
        if (await _db.Players.AnyAsync(p => p.Email == player.Email))
        {
            ModelState.AddModelError(nameof(Player.Email), "A player with this email already exists.");
        }

        if (ModelState.IsValid)
        {
            _db.Players.Add(player);
            await _db.SaveChangesAsync();
            TempData["Success"] = $"Player '{player.InGameName}' created successfully.";
            return RedirectToAction(nameof(Index));
        }

        ViewBag.TeamId = new SelectList(await _db.Teams.OrderBy(t => t.Name).ToListAsync(), "Id", "Name", player.TeamId);
        return View(player);
    }

    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();

        if (!User.IsOrganizer() && User.GetPlayerId() != id.Value)
        {
            return Forbid();
        }

        var player = await _db.Players.FindAsync(id);
        if (player == null) return NotFound();

        ViewBag.TeamId = new SelectList(await _db.Teams.OrderBy(t => t.Name).ToListAsync(), "Id", "Name", player.TeamId);
        return View(player);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Player formModel)
    {
        if (id != formModel.Id) return NotFound();

        if (!User.IsOrganizer() && User.GetPlayerId() != id)
        {
            return Forbid();
        }

        var existing = await _db.Players.FindAsync(id);
        if (existing == null) return NotFound();

        if (await _db.Players.AnyAsync(p => p.Email == formModel.Email && p.Id != id))
        {
            ModelState.AddModelError(nameof(Player.Email), "Another player already uses this email.");
        }

        // Password is optional on edit form; preserve existing if unchanged
        ModelState.Remove(nameof(Player.Password));

        if (ModelState.IsValid)
        {
            existing.FullName = formModel.FullName;
            existing.InGameName = formModel.InGameName;
            existing.Email = formModel.Email;
            existing.PrimaryGame = formModel.PrimaryGame;
            existing.RankTier = formModel.RankTier;
            existing.InGameRole = formModel.InGameRole;

            // Only Organizer may change System Role, Team assignment, or Active flag
            if (User.IsOrganizer())
            {
                existing.Role = formModel.Role;
                existing.TeamId = formModel.TeamId;
                existing.IsActive = formModel.IsActive;
            }

            await _db.SaveChangesAsync();
            TempData["Success"] = $"Player '{existing.InGameName}' updated.";
            return RedirectToAction(nameof(Index));
        }

        ViewBag.TeamId = new SelectList(await _db.Teams.OrderBy(t => t.Name).ToListAsync(), "Id", "Name", formModel.TeamId);
        return View(formModel);
    }

    [Authorize(Roles = "Organizer")]
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();
        var player = await _db.Players.Include(p => p.Team).FirstOrDefaultAsync(p => p.Id == id);
        if (player == null) return NotFound();
        return View(player);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Organizer")]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var player = await _db.Players.FindAsync(id);
        if (player != null)
        {
            _db.Players.Remove(player);
            await _db.SaveChangesAsync();
            TempData["Success"] = $"Player '{player.InGameName}' removed.";
        }
        return RedirectToAction(nameof(Index));
    }
}
