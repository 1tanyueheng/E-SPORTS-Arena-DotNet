using EsportsArena.Shared;
using EsportsArena.Web.Data;
using EsportsArena.Web.Models;
using EsportsArena.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace EsportsArena.Web.Controllers;

[Authorize]
public class TeamsController : Controller
{
    private readonly AppDbContext _db;

    public TeamsController(AppDbContext db)
    {
        _db = db;
    }

    private async Task<bool> CanManageTeamAsync(int teamId)
    {
        if (User.IsOrganizer()) return true;
        if (!User.IsCaptain()) return false;

        var currentPlayer = await _db.Players.AsNoTracking().FirstOrDefaultAsync(p => p.Id == User.GetPlayerId());
        return currentPlayer?.TeamId == teamId;
    }

    public async Task<IActionResult> Index(string? search)
    {
        var query = _db.Teams.Include(t => t.Players).AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(t => t.Name.Contains(search) || t.Tag.Contains(search) || t.GameTitle.Contains(search));
        }

        var currentPlayer = await _db.Players.AsNoTracking().FirstOrDefaultAsync(p => p.Id == User.GetPlayerId());
        ViewBag.MyTeamId = currentPlayer?.TeamId;
        ViewBag.Search = search;
        return View(await query.OrderBy(t => t.ApprovalStatus).ThenBy(t => t.Name).ToListAsync());
    }

    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();
        var team = await _db.Teams
            .AsSplitQuery()
            .Include(t => t.Players)
            .Include(t => t.HomeMatches).ThenInclude(m => m.TeamB)
            .Include(t => t.AwayMatches).ThenInclude(m => m.TeamA)
            .FirstOrDefaultAsync(t => t.Id == id);

        if (team == null) return NotFound();

        var canManage = await CanManageTeamAsync(team.Id);
        ViewBag.CanManage = canManage;
        if (canManage)
        {
            var freeAgents = await _db.Players
                .Where(p => p.TeamId == null && p.IsActive)
                .OrderBy(p => p.InGameName)
                .Select(p => new { p.Id, Label = $"{p.InGameName} ({p.PrimaryGame} • {p.RankTier})" })
                .ToListAsync();
            ViewBag.FreeAgents = new SelectList(freeAgents, "Id", "Label");
        }

        return View(team);
    }

    [Authorize(Roles = "Organizer,Captain,Player")]
    public IActionResult Create()
    {
        return View(new Team());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Organizer,Captain,Player")]
    public async Task<IActionResult> Create(Team team)
    {
        team.Tag = team.Tag.Trim().ToUpperInvariant();
        if (await _db.Teams.AnyAsync(t => t.Tag == team.Tag))
        {
            ModelState.AddModelError(nameof(Team.Tag), "Team tag must be unique.");
        }

        var currentPlayer = await _db.Players.FindAsync(User.GetPlayerId());
        if (!User.IsOrganizer() && currentPlayer != null && string.IsNullOrWhiteSpace(team.CaptainName))
        {
            team.CaptainName = currentPlayer.FullName;
        }

        if (ModelState.IsValid)
        {
            team.CreatedAt = DateTime.UtcNow;
            team.ApprovalStatus = User.IsOrganizer() ? ApprovalStatus.Approved : ApprovalStatus.Pending;

            _db.Teams.Add(team);
            await _db.SaveChangesAsync();

            if (!User.IsOrganizer() && currentPlayer != null && currentPlayer.TeamId == null)
            {
                currentPlayer.TeamId = team.Id;
                if (currentPlayer.Role == UserRole.Player)
                {
                    currentPlayer.Role = UserRole.Captain;
                }
                await _db.SaveChangesAsync();
            }

            TempData["Success"] = team.ApprovalStatus == ApprovalStatus.Approved
                ? $"Team '[{team.Tag}] {team.Name}' created and approved."
                : $"Team '[{team.Tag}] {team.Name}' registered! Waiting for KOSISWA Admin approval.";
            return RedirectToAction(nameof(Index));
        }
        return View(team);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Organizer")]
    public async Task<IActionResult> Approve(int id, ApprovalStatus status)
    {
        var team = await _db.Teams.FindAsync(id);
        if (team == null) return NotFound();

        team.ApprovalStatus = status;
        await _db.SaveChangesAsync();
        TempData["Success"] = $"Team '[{team.Tag}] {team.Name}' marked as {status}.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Organizer,Captain")]
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();
        if (!await CanManageTeamAsync(id.Value)) return Forbid();

        var team = await _db.Teams.FindAsync(id);
        if (team == null) return NotFound();
        return View(team);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Organizer,Captain")]
    public async Task<IActionResult> Edit(int id, Team team)
    {
        if (id != team.Id) return NotFound();
        if (!await CanManageTeamAsync(id)) return Forbid();

        var existing = await _db.Teams.FindAsync(id);
        if (existing == null) return NotFound();

        team.Tag = team.Tag.Trim().ToUpperInvariant();
        if (await _db.Teams.AnyAsync(t => t.Tag == team.Tag && t.Id != id))
        {
            ModelState.AddModelError(nameof(Team.Tag), "Another team already uses this tag.");
        }

        if (ModelState.IsValid)
        {
            existing.Name = team.Name;
            existing.Tag = team.Tag;
            existing.GameTitle = team.GameTitle;
            existing.CaptainName = team.CaptainName;
            existing.CoachName = team.CoachName;

            await _db.SaveChangesAsync();
            TempData["Success"] = $"Team '{existing.Name}' updated.";
            return RedirectToAction(nameof(Details), new { id });
        }
        return View(team);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Organizer,Captain")]
    public async Task<IActionResult> AddMember(int teamId, int playerId, string inGameRole)
    {
        if (!await CanManageTeamAsync(teamId)) return Forbid();

        var player = await _db.Players.FindAsync(playerId);
        if (player == null) return NotFound();
        if (player.TeamId != null && player.TeamId != teamId)
        {
            TempData["Error"] = $"{player.InGameName} is already assigned to another team.";
            return RedirectToAction(nameof(Details), new { id = teamId });
        }

        player.TeamId = teamId;
        if (!string.IsNullOrWhiteSpace(inGameRole))
        {
            player.InGameRole = inGameRole.Trim();
        }
        await _db.SaveChangesAsync();
        TempData["Success"] = $"Added {player.InGameName} to roster as {player.InGameRole}.";
        return RedirectToAction(nameof(Details), new { id = teamId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Organizer,Captain")]
    public async Task<IActionResult> UpdateMemberRole(int teamId, int playerId, string inGameRole)
    {
        if (!await CanManageTeamAsync(teamId)) return Forbid();

        var player = await _db.Players.FirstOrDefaultAsync(p => p.Id == playerId && p.TeamId == teamId);
        if (player == null) return NotFound();

        player.InGameRole = string.IsNullOrWhiteSpace(inGameRole) ? "Flex" : inGameRole.Trim();
        await _db.SaveChangesAsync();
        TempData["Success"] = $"Updated {player.InGameName}'s role to {player.InGameRole}.";
        return RedirectToAction(nameof(Details), new { id = teamId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Organizer,Captain")]
    public async Task<IActionResult> RemoveMember(int teamId, int playerId)
    {
        if (!await CanManageTeamAsync(teamId)) return Forbid();

        if (!User.IsOrganizer() && playerId == User.GetPlayerId())
        {
            TempData["Error"] = "Captains cannot remove themselves from their own team.";
            return RedirectToAction(nameof(Details), new { id = teamId });
        }

        var player = await _db.Players.FirstOrDefaultAsync(p => p.Id == playerId && p.TeamId == teamId);
        if (player == null) return NotFound();

        player.TeamId = null;
        await _db.SaveChangesAsync();
        TempData["Success"] = $"Removed {player.InGameName} from the roster (now a Free Agent).";
        return RedirectToAction(nameof(Details), new { id = teamId });
    }

    [Authorize(Roles = "Organizer")]
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();
        var team = await _db.Teams.Include(t => t.Players).FirstOrDefaultAsync(t => t.Id == id);
        if (team == null) return NotFound();
        return View(team);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Organizer")]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var team = await _db.Teams.FindAsync(id);
        if (team != null)
        {
            var hasMatches = await _db.Matches.AnyAsync(m => m.TeamAId == id || m.TeamBId == id);
            if (hasMatches)
            {
                TempData["Error"] = "Cannot delete a team that has scheduled or completed tournament matches. Remove those matches first.";
                return RedirectToAction(nameof(Index));
            }
            _db.Teams.Remove(team);
            await _db.SaveChangesAsync();
            TempData["Success"] = $"Team '{team.Name}' deleted.";
        }
        return RedirectToAction(nameof(Index));
    }
}
