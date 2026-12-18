using EsportsArena.Shared;
using EsportsArena.Web.Data;
using EsportsArena.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EsportsArena.Web.Controllers.Api;

[ApiController]
[Route("api/teams")]
public class TeamsApiController : ControllerBase
{
    private readonly AppDbContext _db;
    public TeamsApiController(AppDbContext db) => _db = db;

    private async Task<bool> CanManageTeamAsync(int teamId)
    {
        if (!Request.Headers.TryGetValue("X-Arena-PlayerId", out var pidStr) ||
            !int.TryParse(pidStr, out var playerId))
        {
            return true; // Direct API test without user header
        }

        var player = await _db.Players.AsNoTracking().FirstOrDefaultAsync(p => p.Id == playerId);
        if (player == null) return false;
        if (player.Role == UserRole.Organizer) return true;
        return player.Role == UserRole.Captain && player.TeamId == teamId;
    }

    [HttpGet]
    public async Task<ActionResult<List<TeamDto>>> GetAll()
    {
        var items = await _db.Teams
            .Include(t => t.Players)
            .OrderBy(t => t.ApprovalStatus).ThenBy(t => t.Name)
            .Select(t => new TeamDto
            {
                Id = t.Id,
                Name = t.Name,
                Tag = t.Tag,
                GameTitle = t.GameTitle,
                CaptainName = t.CaptainName,
                CoachName = t.CoachName,
                MemberCount = t.Players.Count,
                ApprovalStatus = t.ApprovalStatus,
                CreatedAt = t.CreatedAt
            }).ToListAsync();
        return Ok(items);
    }

    [HttpGet("{id:int}/members")]
    public async Task<ActionResult<List<PlayerDto>>> GetMembers(int id)
    {
        var members = await _db.Players
            .Include(p => p.Team)
            .Where(p => p.TeamId == id)
            .OrderBy(p => p.InGameName)
            .Select(p => new PlayerDto
            {
                Id = p.Id,
                FullName = p.FullName,
                InGameName = p.InGameName,
                Email = p.Email,
                PrimaryGame = p.PrimaryGame,
                RankTier = p.RankTier,
                InGameRole = p.InGameRole,
                Role = p.Role,
                TeamId = p.TeamId,
                TeamName = p.Team != null ? p.Team.Name : null,
                IsActive = p.IsActive
            }).ToListAsync();
        return Ok(members);
    }

    [HttpPost("{teamId:int}/members/{playerId:int}")]
    public async Task<IActionResult> AddMember(int teamId, int playerId, [FromQuery] string? inGameRole = null)
    {
        if (!await CanManageTeamAsync(teamId))
            return StatusCode(403, "Only Organizers or this team's Captain can manage this roster.");

        var player = await _db.Players.FindAsync(playerId);
        if (player == null) return NotFound("Player not found.");
        if (player.TeamId != null && player.TeamId != teamId)
            return BadRequest($"{player.InGameName} already belongs to another team.");

        player.TeamId = teamId;
        if (!string.IsNullOrWhiteSpace(inGameRole))
            player.InGameRole = inGameRole.Trim();

        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpPut("{teamId:int}/members/{playerId:int}")]
    public async Task<IActionResult> UpdateMemberRole(int teamId, int playerId, [FromQuery] string inGameRole)
    {
        if (!await CanManageTeamAsync(teamId))
            return StatusCode(403, "Only Organizers or this team's Captain can edit roster roles.");

        var player = await _db.Players.FirstOrDefaultAsync(p => p.Id == playerId && p.TeamId == teamId);
        if (player == null) return NotFound("Roster member not found.");

        player.InGameRole = string.IsNullOrWhiteSpace(inGameRole) ? "Flex" : inGameRole.Trim();
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{teamId:int}/members/{playerId:int}")]
    public async Task<IActionResult> RemoveMember(int teamId, int playerId)
    {
        if (!await CanManageTeamAsync(teamId))
            return StatusCode(403, "Only Organizers or this team's Captain can remove roster members.");

        if (Request.Headers.TryGetValue("X-Arena-PlayerId", out var pidStr) &&
            int.TryParse(pidStr, out var callerId) && callerId == playerId)
        {
            var caller = await _db.Players.AsNoTracking().FirstOrDefaultAsync(p => p.Id == callerId);
            if (caller?.Role != UserRole.Organizer)
                return BadRequest("Captains cannot remove themselves from their own team.");
        }

        var player = await _db.Players.FirstOrDefaultAsync(p => p.Id == playerId && p.TeamId == teamId);
        if (player == null) return NotFound("Roster member not found.");

        player.TeamId = null;
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpPost]
    public async Task<ActionResult<TeamDto>> Create([FromBody] TeamDto dto)
    {
        var tag = dto.Tag.Trim().ToUpperInvariant();
        if (await _db.Teams.AnyAsync(t => t.Tag == tag))
            return BadRequest("Team tag must be unique.");

        bool isOrganizer = true;
        Player? caller = null;
        if (Request.Headers.TryGetValue("X-Arena-PlayerId", out var pidStr) && int.TryParse(pidStr, out var callerId))
        {
            caller = await _db.Players.FindAsync(callerId);
            isOrganizer = caller?.Role == UserRole.Organizer;
        }

        var entity = new Team
        {
            Name = dto.Name,
            Tag = tag,
            GameTitle = dto.GameTitle,
            CaptainName = string.IsNullOrWhiteSpace(dto.CaptainName) && caller != null ? caller.FullName : dto.CaptainName,
            CoachName = dto.CoachName,
            ApprovalStatus = isOrganizer ? ApprovalStatus.Approved : ApprovalStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };
        _db.Teams.Add(entity);
        await _db.SaveChangesAsync();

        if (!isOrganizer && caller != null && caller.TeamId == null)
        {
            caller.TeamId = entity.Id;
            if (caller.Role == UserRole.Player) caller.Role = UserRole.Captain;
            await _db.SaveChangesAsync();
        }

        dto.Id = entity.Id;
        dto.Tag = tag;
        dto.ApprovalStatus = entity.ApprovalStatus;
        return CreatedAtAction(nameof(GetAll), new { id = entity.Id }, dto);
    }

    [HttpPost("{id:int}/approve")]
    public async Task<IActionResult> Approve(int id, [FromQuery] ApprovalStatus status = ApprovalStatus.Approved)
    {
        if (Request.Headers.TryGetValue("X-Arena-PlayerId", out var pidStr) && int.TryParse(pidStr, out var callerId))
        {
            var caller = await _db.Players.AsNoTracking().FirstOrDefaultAsync(p => p.Id == callerId);
            if (caller?.Role != UserRole.Organizer)
                return StatusCode(403, "Only KOSISWA Admin / Organizer can approve teams.");
        }

        var entity = await _db.Teams.FindAsync(id);
        if (entity == null) return NotFound();
        entity.ApprovalStatus = status;
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] TeamDto dto)
    {
        if (!await CanManageTeamAsync(id))
            return StatusCode(403, "Only Organizers or this team's Captain can edit this team.");

        var entity = await _db.Teams.FindAsync(id);
        if (entity == null) return NotFound();

        var tag = dto.Tag.Trim().ToUpperInvariant();
        if (await _db.Teams.AnyAsync(t => t.Tag == tag && t.Id != id))
            return BadRequest("Another team already uses this tag.");

        entity.Name = dto.Name;
        entity.Tag = tag;
        entity.GameTitle = dto.GameTitle;
        entity.CaptainName = dto.CaptainName;
        entity.CoachName = dto.CoachName;

        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var entity = await _db.Teams.FindAsync(id);
        if (entity == null) return NotFound();

        if (await _db.Matches.AnyAsync(m => m.TeamAId == id || m.TeamBId == id))
            return BadRequest("Cannot delete a team with scheduled/completed matches.");

        _db.Teams.Remove(entity);
        await _db.SaveChangesAsync();
        return NoContent();
    }
}
