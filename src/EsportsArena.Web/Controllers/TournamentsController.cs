using System.Text;
using EsportsArena.Shared;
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
            .Include(t => t.Registrations)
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
            .Include(t => t.Registrations).ThenInclude(r => r.Team)
            .FirstOrDefaultAsync(t => t.Id == id);

        if (tournament == null) return NotFound();

        var currentPlayer = await _db.Players
            .Include(p => p.Team)
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == User.GetPlayerId());

        ViewBag.Standings = await _arena.GetStandingsAsync(id.Value);
        ViewBag.MyTeam = currentPlayer?.Team;
        ViewBag.MyRegistration = currentPlayer?.TeamId != null
            ? tournament.Registrations.FirstOrDefault(r => r.TeamId == currentPlayer.TeamId.Value)
            : null;

        if (User.IsOrganizer())
        {
            var registeredIds = tournament.Registrations.Select(r => r.TeamId).ToHashSet();
            ViewBag.AvailableTeams = await _db.Teams
                .Where(t => t.ApprovalStatus == ApprovalStatus.Approved && !registeredIds.Contains(t.Id))
                .OrderBy(t => t.Name)
                .ToListAsync();
        }

        return View(tournament);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Organizer,Captain")]
    public async Task<IActionResult> RegisterTeam(int tournamentId, int? teamId, string? notes)
    {
        var tournament = await _db.Tournaments
            .Include(t => t.Registrations)
            .FirstOrDefaultAsync(t => t.Id == tournamentId);
        if (tournament == null) return NotFound();

        int resolvedTeamId;
        if (User.IsOrganizer() && teamId.HasValue)
        {
            resolvedTeamId = teamId.Value;
        }
        else
        {
            var player = await _db.Players.AsNoTracking().FirstOrDefaultAsync(p => p.Id == User.GetPlayerId());
            if (player?.TeamId == null)
            {
                TempData["Error"] = "You must create or join a team before registering for a tournament.";
                return RedirectToAction(nameof(Details), new { id = tournamentId });
            }
            resolvedTeamId = player.TeamId.Value;
        }

        var team = await _db.Teams.FindAsync(resolvedTeamId);
        if (team == null) return NotFound();
        if (team.ApprovalStatus != ApprovalStatus.Approved && !User.IsOrganizer())
        {
            TempData["Error"] = $"Team '[{team.Tag}] {team.Name}' is still {team.ApprovalStatus}. KOSISWA Admin must approve your team first.";
            return RedirectToAction(nameof(Details), new { id = tournamentId });
        }

        if (await _db.TournamentRegistrations.AnyAsync(r => r.TournamentId == tournamentId && r.TeamId == resolvedTeamId))
        {
            TempData["Error"] = $"Team '[{team.Tag}] {team.Name}' is already registered in this tournament.";
            return RedirectToAction(nameof(Details), new { id = tournamentId });
        }

        var approvedCount = tournament.Registrations.Count(r => r.Status == ApprovalStatus.Approved);
        if (approvedCount >= tournament.MaxTeams)
        {
            TempData["Error"] = "Tournament has reached its maximum team capacity.";
            return RedirectToAction(nameof(Details), new { id = tournamentId });
        }

        var reg = new TournamentRegistration
        {
            TournamentId = tournamentId,
            TeamId = resolvedTeamId,
            RegisteredAt = DateTime.Now,
            Status = User.IsOrganizer() ? ApprovalStatus.Approved : ApprovalStatus.Pending,
            Notes = string.IsNullOrWhiteSpace(notes) ? $"Registered by {User.Identity?.Name}" : notes.Trim()
        };

        _db.TournamentRegistrations.Add(reg);
        await _db.SaveChangesAsync();

        TempData["Success"] = reg.Status == ApprovalStatus.Approved
            ? $"Team '[{team.Tag}] {team.Name}' added & approved."
            : $"Team '[{team.Tag}] {team.Name}' registered! Waiting for KOSISWA Admin approval.";
        return RedirectToAction(nameof(Details), new { id = tournamentId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Organizer")]
    public async Task<IActionResult> ApproveRegistration(int id, ApprovalStatus status)
    {
        var reg = await _db.TournamentRegistrations
            .Include(r => r.Team)
            .Include(r => r.Tournament).ThenInclude(t => t!.Registrations)
            .FirstOrDefaultAsync(r => r.Id == id);
        if (reg == null) return NotFound();

        if (status == ApprovalStatus.Approved && reg.Tournament != null)
        {
            var approvedCount = reg.Tournament.Registrations.Count(r => r.Status == ApprovalStatus.Approved && r.Id != id);
            if (approvedCount >= reg.Tournament.MaxTeams)
            {
                TempData["Error"] = "Cannot approve: tournament MaxTeams limit reached.";
                return RedirectToAction(nameof(Details), new { id = reg.TournamentId });
            }
        }

        reg.Status = status;
        await _db.SaveChangesAsync();
        TempData["Success"] = $"Registration for '[{reg.Team?.Tag}] {reg.Team?.Name}' marked as {status}.";
        return RedirectToAction(nameof(Details), new { id = reg.TournamentId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Organizer")]
    public async Task<IActionResult> AutoArrangeMatches(int tournamentId)
    {
        var tournament = await _db.Tournaments
            .Include(t => t.Matches)
            .Include(t => t.Registrations).ThenInclude(r => r.Team)
            .FirstOrDefaultAsync(t => t.Id == tournamentId);
        if (tournament == null) return NotFound();

        var approvedTeams = tournament.Registrations
            .Where(r => r.Status == ApprovalStatus.Approved)
            .Select(r => r.TeamId)
            .Distinct()
            .ToList();

        if (approvedTeams.Count < 2)
        {
            TempData["Error"] = "At least 2 Approved teams are required before arranging matches.";
            return RedirectToAction(nameof(Details), new { id = tournamentId });
        }

        var existingPairs = tournament.Matches
            .Select(m => (Math.Min(m.TeamAId, m.TeamBId), Math.Max(m.TeamAId, m.TeamBId)))
            .ToHashSet();

        var baseSlot = tournament.StartDate.Date.AddHours(20);
        if (baseSlot < DateTime.Now) baseSlot = DateTime.Today.AddDays(1).AddHours(20);

        int created = 0;
        for (int i = 0; i < approvedTeams.Count; i++)
        {
            for (int j = i + 1; j < approvedTeams.Count; j++)
            {
                var a = approvedTeams[i];
                var b = approvedTeams[j];
                var pair = (Math.Min(a, b), Math.Max(a, b));
                if (existingPairs.Contains(pair)) continue;

                _db.Matches.Add(new Match
                {
                    TournamentId = tournamentId,
                    TeamAId = a,
                    TeamBId = b,
                    ScoreA = 0,
                    ScoreB = 0,
                    ScheduledAt = baseSlot.AddMinutes(created * 45),
                    Status = MatchStatus.Scheduled
                });
                existingPairs.Add(pair);
                created++;
            }
        }

        await _db.SaveChangesAsync();
        TempData["Success"] = created > 0
            ? $"Auto-arranged {created} new match fixture(s) for {approvedTeams.Count} approved teams!"
            : "All approved team pairings already have scheduled matches.";
        return RedirectToAction(nameof(Details), new { id = tournamentId });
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
    [Authorize(Roles = "Organizer")]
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
    [Authorize(Roles = "Organizer")]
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
    [Authorize(Roles = "Organizer")]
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
