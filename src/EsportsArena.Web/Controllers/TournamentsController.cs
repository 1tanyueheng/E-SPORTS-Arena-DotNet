using System.Text;
using EsportsArena.Web.Data;
using EsportsArena.Web.Models;
using EsportsArena.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EsportsArena.Web.Controllers;

[Authorize]
public class TournamentsController : Controller
{
    private readonly AppDbContext _db;
    private readonly ArenaService _arena;

    public TournamentsController(AppDbContext db, ArenaService arena)
    {
        _db = db;
        _arena = arena;
    }

    public async Task<IActionResult> Index()
    {
        var list = await _db.Tournaments
            .Include(t => t.Matches)
            .OrderByDescending(t => t.StartDate)
            .ToListAsync();
        return View(list);
    }

    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();
        var tournament = await _db.Tournaments
            .AsSplitQuery()
            .Include(t => t.Matches).ThenInclude(m => m.TeamA)
            .Include(t => t.Matches).ThenInclude(m => m.TeamB)
            .FirstOrDefaultAsync(t => t.Id == id);

        if (tournament == null) return NotFound();

        ViewBag.Standings = await _arena.GetStandingsAsync(id.Value);
        return View(tournament);
    }

    public async Task<IActionResult> ExportScheduleCsv(int id)
    {
        var tournament = await _db.Tournaments
            .AsSplitQuery()
            .Include(t => t.Matches).ThenInclude(m => m.TeamA)
            .Include(t => t.Matches).ThenInclude(m => m.TeamB)
            .FirstOrDefaultAsync(t => t.Id == id);

        if (tournament == null) return NotFound();

        var sb = new StringBuilder();
        sb.AppendLine("MatchId,Tournament,ScheduledAt,TeamA,ScoreA,ScoreB,TeamB,Status,Winner");
        foreach (var m in tournament.Matches.OrderBy(x => x.ScheduledAt))
        {
            sb.AppendLine($"{m.Id},\"{tournament.Name}\",{m.ScheduledAt:yyyy-MM-dd HH:mm},\"{m.TeamA?.Name}\",{m.ScoreA},{m.ScoreB},\"{m.TeamB?.Name}\",{m.Status},\"{m.WinnerTeamName}\"");
        }

        return File(Encoding.UTF8.GetBytes(sb.ToString()), "text/csv", $"Tournament_{id}_Matches.csv");
    }

    [Authorize(Roles = "Organizer")]
    public IActionResult Create()
    {
        return View(new Tournament());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Tournament tournament)
    {
        if (tournament.EndDate < tournament.StartDate)
        {
            ModelState.AddModelError(nameof(Tournament.EndDate), "End date must be on or after start date.");
        }

        if (ModelState.IsValid)
        {
            _db.Tournaments.Add(tournament);
            await _db.SaveChangesAsync();
            TempData["Success"] = $"Tournament '{tournament.Name}' created.";
            return RedirectToAction(nameof(Index));
        }
        return View(tournament);
    }

    [Authorize(Roles = "Organizer")]
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();
        var tournament = await _db.Tournaments.FindAsync(id);
        if (tournament == null) return NotFound();
        return View(tournament);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Tournament tournament)
    {
        if (id != tournament.Id) return NotFound();
        if (tournament.EndDate < tournament.StartDate)
        {
            ModelState.AddModelError(nameof(Tournament.EndDate), "End date must be on or after start date.");
        }

        if (ModelState.IsValid)
        {
            _db.Update(tournament);
            await _db.SaveChangesAsync();
            TempData["Success"] = $"Tournament '{tournament.Name}' updated.";
            return RedirectToAction(nameof(Index));
        }
        return View(tournament);
    }

    [Authorize(Roles = "Organizer")]
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();
        var tournament = await _db.Tournaments.Include(t => t.Matches).FirstOrDefaultAsync(t => t.Id == id);
        if (tournament == null) return NotFound();
        return View(tournament);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var tournament = await _db.Tournaments.FindAsync(id);
        if (tournament != null)
        {
            _db.Tournaments.Remove(tournament);
            await _db.SaveChangesAsync();
            TempData["Success"] = $"Tournament '{tournament.Name}' deleted.";
        }
        return RedirectToAction(nameof(Index));
    }
}
