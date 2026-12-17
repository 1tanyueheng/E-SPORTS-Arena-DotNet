using EsportsArena.Shared;
using EsportsArena.Web.Data;
using EsportsArena.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EsportsArena.Web.Controllers.Api;

[ApiController]
[Route("api/players")]
public class PlayersApiController : ControllerBase
{
    private readonly AppDbContext _db;
    public PlayersApiController(AppDbContext db) => _db = db;

    private async Task<(int? CallerId, bool IsOrganizer)> GetCallerAsync()
    {
        if (!Request.Headers.TryGetValue("X-Arena-PlayerId", out var pidStr) ||
            !int.TryParse(pidStr, out var playerId))
        {
            return (null, true);
        }

        var player = await _db.Players.AsNoTracking().FirstOrDefaultAsync(p => p.Id == playerId);
        return (playerId, player?.Role == UserRole.Organizer);
    }

    [HttpGet]
    public async Task<ActionResult<List<PlayerDto>>> GetAll()
    {
        var items = await _db.Players
            .Include(p => p.Team)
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
        return Ok(items);
    }

    [HttpPost]
    public async Task<ActionResult<PlayerDto>> Create([FromBody] PlayerDto dto)
    {
        var (_, isOrganizer) = await GetCallerAsync();
        if (!isOrganizer) return StatusCode(403, "Only Organizers can register new players directly.");

        if (await _db.Players.AnyAsync(p => p.Email == dto.Email))
            return BadRequest("Email already registered.");

        var entity = new Player
        {
            FullName = dto.FullName,
            InGameName = dto.InGameName,
            Email = dto.Email,
            PrimaryGame = dto.PrimaryGame,
            RankTier = dto.RankTier,
            InGameRole = dto.InGameRole,
            Role = dto.Role,
            TeamId = dto.TeamId,
            IsActive = dto.IsActive
        };
        _db.Players.Add(entity);
        await _db.SaveChangesAsync();
        dto.Id = entity.Id;
        return CreatedAtAction(nameof(GetAll), new { id = entity.Id }, dto);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] PlayerDto dto)
    {
        var (callerId, isOrganizer) = await GetCallerAsync();
        if (!isOrganizer && callerId.HasValue && callerId.Value != id)
            return StatusCode(403, "You can only edit your own profile.");

        var entity = await _db.Players.FindAsync(id);
        if (entity == null) return NotFound();

        if (await _db.Players.AnyAsync(p => p.Email == dto.Email && p.Id != id))
            return BadRequest("Email already used by another player.");

        entity.FullName = dto.FullName;
        entity.InGameName = dto.InGameName;
        entity.Email = dto.Email;
        entity.PrimaryGame = dto.PrimaryGame;
        entity.RankTier = dto.RankTier;
        entity.InGameRole = dto.InGameRole;

        if (isOrganizer)
        {
            entity.Role = dto.Role;
            entity.TeamId = dto.TeamId;
            entity.IsActive = dto.IsActive;
        }

        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var (_, isOrganizer) = await GetCallerAsync();
        if (!isOrganizer) return StatusCode(403, "Only Organizers can delete players.");

        var entity = await _db.Players.FindAsync(id);
        if (entity == null) return NotFound();
        _db.Players.Remove(entity);
        await _db.SaveChangesAsync();
        return NoContent();
    }
}
