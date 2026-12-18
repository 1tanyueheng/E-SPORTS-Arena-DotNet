using EsportsArena.Web.Data;
using EsportsArena.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EsportsArena.Web.Controllers;

[Authorize]
public class GamesController : Controller
{
    private readonly AppDbContext _db;

    public GamesController(AppDbContext db) => _db = db;

    public async Task<IActionResult> Index()
    {
        var games = await _db.Games.OrderBy(g => g.Platform).ThenBy(g => g.Title).ToListAsync();
        return View(games);
    }

    [Authorize(Roles = "Organizer")]
    public IActionResult Create() => View(new Game());

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Organizer")]
    public async Task<IActionResult> Create(Game game)
    {
        if (ModelState.IsValid)
        {
            _db.Games.Add(game);
            await _db.SaveChangesAsync();
            TempData["Success"] = $"Game '{game.Title}' added.";
            return RedirectToAction(nameof(Index));
        }
        return View(game);
    }

    [Authorize(Roles = "Organizer")]
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();
        var game = await _db.Games.FindAsync(id);
        return game == null ? NotFound() : View(game);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Organizer")]
    public async Task<IActionResult> Edit(int id, Game game)
    {
        if (id != game.Id) return NotFound();
        if (ModelState.IsValid)
        {
            _db.Update(game);
            await _db.SaveChangesAsync();
            TempData["Success"] = $"Game '{game.Title}' updated.";
            return RedirectToAction(nameof(Index));
        }
        return View(game);
    }

    [Authorize(Roles = "Organizer")]
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();
        var game = await _db.Games.FindAsync(id);
        return game == null ? NotFound() : View(game);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Organizer")]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var game = await _db.Games.FindAsync(id);
        if (game != null)
        {
            _db.Games.Remove(game);
            await _db.SaveChangesAsync();
            TempData["Success"] = $"Game '{game.Title}' deleted.";
        }
        return RedirectToAction(nameof(Index));
    }
}
