using EsportsArena.Web.Data;
using EsportsArena.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace EsportsArena.Web.Controllers;

[Authorize]
public class MatchesController : Controller
{
    private readonly AppDbContext _db;

    public MatchesController(AppDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        var matches = await _db.Matches
            .Include(m => m.Tournament)
            .Include(m => m.TeamA)
            .Include(m => m.TeamB)
            .OrderByDescending(m => m.ScheduledAt)
            .ToListAsync();
        return View(matches);
    }

    [Authorize(Roles = "Organizer")]
    public async Task<IActionResult> Create(int? tournamentId)
    {
        await PopulateDropdowns(tournamentId);
        return View(new Match { TournamentId = tournamentId ?? 0, ScheduledAt = DateTime.Now.AddHours(2) });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Match match)
    {
        if (match.TeamAId == match.TeamBId)
        {
            ModelState.AddModelError(nameof(Match.TeamBId), "Team A and Team B must be different teams.");
        }

        if (ModelState.IsValid)
        {
            _db.Matches.Add(match);
            await _db.SaveChangesAsync();
            TempData["Success"] = "Match fixture scheduled.";
            return RedirectToAction(nameof(Index));
        }

        await PopulateDropdowns(match.TournamentId, match.TeamAId, match.TeamBId);
        return View(match);
    }

    [Authorize(Roles = "Organizer")]
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();
        var match = await _db.Matches.FindAsync(id);
        if (match == null) return NotFound();

        await PopulateDropdowns(match.TournamentId, match.TeamAId, match.TeamBId);
        return View(match);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Match match)
    {
        if (id != match.Id) return NotFound();
        if (match.TeamAId == match.TeamBId)
        {
            ModelState.AddModelError(nameof(Match.TeamBId), "Team A and Team B must be different teams.");
        }

        if (ModelState.IsValid)
        {
            _db.Update(match);
            await _db.SaveChangesAsync();
            TempData["Success"] = "Match score & status updated (standings recalculated).";
            return RedirectToAction(nameof(Index));
        }

        await PopulateDropdowns(match.TournamentId, match.TeamAId, match.TeamBId);
        return View(match);
    }

    [Authorize(Roles = "Organizer")]
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();
        var match = await _db.Matches
            .Include(m => m.Tournament)
            .Include(m => m.TeamA)
            .Include(m => m.TeamB)
            .FirstOrDefaultAsync(m => m.Id == id);
        if (match == null) return NotFound();
        return View(match);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var match = await _db.Matches.FindAsync(id);
        if (match != null)
        {
            _db.Matches.Remove(match);
            await _db.SaveChangesAsync();
            TempData["Success"] = "Match deleted.";
        }
        return RedirectToAction(nameof(Index));
    }

    private async Task PopulateDropdowns(int? tournamentId = null, int? teamAId = null, int? teamBId = null)
    {
        ViewBag.TournamentId = new SelectList(await _db.Tournaments.OrderBy(t => t.Name).ToListAsync(), "Id", "Name", tournamentId);
        var teams = await _db.Teams.OrderBy(t => t.Name).ToListAsync();
        ViewBag.TeamAId = new SelectList(teams, "Id", "Name", teamAId);
        ViewBag.TeamBId = new SelectList(teams, "Id", "Name", teamBId);
    }
}
