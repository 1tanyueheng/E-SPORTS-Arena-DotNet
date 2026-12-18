using EsportsArena.Shared;
using EsportsArena.Web.Data;
using EsportsArena.Web.Models;
using EsportsArena.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EsportsArena.Web.Controllers.Api;

[ApiController]
[Route("api/tournaments")]
public class TournamentsApiController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly ArenaService _arena;

    public TournamentsApiController(AppDbContext db, ArenaService arena)
    {
        _db = db;
        _arena = arena;
    }

    [HttpGet]
    public async Task<ActionResult<List<TournamentDto>>> GetAll()
    {
        var items = await _db.Tournaments
            .Include(t => t.Matches)
            .OrderByDescending(t => t.StartDate)
            .Select(t => new TournamentDto
            {
                Id = t.Id,
                Name = t.Name,
                GameTitle = t.GameTitle,
                Format = t.Format,
                StartDate = t.StartDate,
                EndDate = t.EndDate,
                PrizePool = t.PrizePool,
                MaxTeams = t.MaxTeams,
                Status = t.Status,
                MatchCount = t.Matches.Count
            }).ToListAsync();
        return Ok(items);
    }

    [HttpGet("{id:int}/standings")]
    public async Task<ActionResult<List<StandingRowDto>>> GetStandings(int id)
        => Ok(await _arena.GetStandingsAsync(id));

    [HttpGet("standings")]
    public async Task<ActionResult<List<StandingRowDto>>> GetOverallStandings()
        => Ok(await _arena.GetStandingsAsync());

    [HttpGet("{id:int}/registrations")]
    public async Task<ActionResult<List<TournamentRegistrationDto>>> GetRegistrations(int id)
    {
        var items = await _db.TournamentRegistrations
            .Include(r => r.Team)
            .Where(r => r.TournamentId == id)
            .OrderBy(r => r.Status).ThenBy(r => r.RegisteredAt)
            .Select(r => new TournamentRegistrationDto
            {
                Id = r.Id,
                TournamentId = r.TournamentId,
                TeamId = r.TeamId,
                TeamName = r.Team != null ? r.Team.Name : "",
                TeamTag = r.Team != null ? r.Team.Tag : "",
                CaptainName = r.Team != null ? r.Team.CaptainName : "",
                RegisteredAt = r.RegisteredAt,
                Status = r.Status,
                Notes = r.Notes
            }).ToListAsync();
        return Ok(items);
    }

    [HttpPost("{id:int}/register")]
    public async Task<IActionResult> RegisterTeam(int id, [FromQuery] int teamId, [FromQuery] string? notes = null)
    {
        var tournament = await _db.Tournaments.Include(t => t.Registrations).FirstOrDefaultAsync(t => t.Id == id);
        if (tournament == null) return NotFound("Tournament not found.");

        var team = await _db.Teams.FindAsync(teamId);
        if (team == null) return NotFound("Team not found.");

        bool isOrganizer = true;
        if (Request.Headers.TryGetValue("X-Arena-PlayerId", out var pidStr) && int.TryParse(pidStr, out var callerId))
        {
            var caller = await _db.Players.AsNoTracking().FirstOrDefaultAsync(p => p.Id == callerId);
            isOrganizer = caller?.Role == UserRole.Organizer;
            if (!isOrganizer && caller?.TeamId != teamId)
                return StatusCode(403, "Captains can only register their own team.");
        }

        if (!isOrganizer && team.ApprovalStatus != ApprovalStatus.Approved)
            return BadRequest("Your team must be approved by KOSISWA Admin before joining a tournament.");

        if (await _db.TournamentRegistrations.AnyAsync(r => r.TournamentId == id && r.TeamId == teamId))
            return BadRequest("Team is already registered in this tournament.");

        _db.TournamentRegistrations.Add(new TournamentRegistration
        {
            TournamentId = id,
            TeamId = teamId,
            RegisteredAt = DateTime.Now,
            Status = isOrganizer ? ApprovalStatus.Approved : ApprovalStatus.Pending,
            Notes = notes
        });
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpPost("registrations/{regId:int}/approve")]
    public async Task<IActionResult> ApproveRegistration(int regId, [FromQuery] ApprovalStatus status = ApprovalStatus.Approved)
    {
        var reg = await _db.TournamentRegistrations.Include(r => r.Tournament).ThenInclude(t => t!.Registrations).FirstOrDefaultAsync(r => r.Id == regId);
        if (reg == null) return NotFound();
        if (status == ApprovalStatus.Approved && reg.Tournament != null)
        {
            if (reg.Tournament.Registrations.Count(r => r.Status == ApprovalStatus.Approved && r.Id != regId) >= reg.Tournament.MaxTeams)
                return BadRequest("Tournament max teams limit reached.");
        }
        reg.Status = status;
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpPost("{id:int}/arrange")]
    public async Task<ActionResult<int>> ArrangeMatches(int id)
    {
        var tournament = await _db.Tournaments
            .Include(t => t.Matches)
            .Include(t => t.Registrations)
            .FirstOrDefaultAsync(t => t.Id == id);
        if (tournament == null) return NotFound();

        var approvedTeams = tournament.Registrations
            .Where(r => r.Status == ApprovalStatus.Approved)
            .Select(r => r.TeamId)
            .Distinct()
            .ToList();

        if (approvedTeams.Count < 2)
            return BadRequest("At least 2 Approved teams are required to arrange matches.");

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
                    TournamentId = id,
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
        return Ok(created);
    }

    [HttpPost]
    public async Task<ActionResult<TournamentDto>> Create([FromBody] TournamentDto dto)
    {
        if (dto.EndDate < dto.StartDate)
            return BadRequest("End date must be on or after start date.");

        var entity = new Tournament
        {
            Name = dto.Name,
            GameTitle = dto.GameTitle,
            Format = dto.Format,
            StartDate = dto.StartDate,
            EndDate = dto.EndDate,
            PrizePool = dto.PrizePool,
            MaxTeams = dto.MaxTeams,
            Status = dto.Status
        };
        _db.Tournaments.Add(entity);
        await _db.SaveChangesAsync();
        dto.Id = entity.Id;
        return CreatedAtAction(nameof(GetAll), new { id = entity.Id }, dto);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] TournamentDto dto)
    {
        var entity = await _db.Tournaments.FindAsync(id);
        if (entity == null) return NotFound();

        entity.Name = dto.Name;
        entity.GameTitle = dto.GameTitle;
        entity.Format = dto.Format;
        entity.StartDate = dto.StartDate;
        entity.EndDate = dto.EndDate;
        entity.PrizePool = dto.PrizePool;
        entity.MaxTeams = dto.MaxTeams;
        entity.Status = dto.Status;
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var entity = await _db.Tournaments.FindAsync(id);
        if (entity == null) return NotFound();
        _db.Tournaments.Remove(entity);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpGet("/api/matches")]
    public async Task<ActionResult<List<MatchDto>>> GetMatches()
    {
        var list = await _db.Matches
            .Include(m => m.Tournament)
            .Include(m => m.TeamA)
            .Include(m => m.TeamB)
            .OrderByDescending(m => m.ScheduledAt)
            .Select(m => new MatchDto
            {
                Id = m.Id,
                TournamentId = m.TournamentId,
                TournamentName = m.Tournament != null ? m.Tournament.Name : "",
                TeamAId = m.TeamAId,
                TeamAName = m.TeamA != null ? m.TeamA.Name : "",
                TeamBId = m.TeamBId,
                TeamBName = m.TeamB != null ? m.TeamB.Name : "",
                ScoreA = m.ScoreA,
                ScoreB = m.ScoreB,
                ScheduledAt = m.ScheduledAt,
                Status = m.Status,
                WinnerTeamName = m.Status != MatchStatus.Completed
                    ? "TBD"
                    : m.ScoreA > m.ScoreB ? (m.TeamA != null ? m.TeamA.Name : "Team A")
                    : m.ScoreB > m.ScoreA ? (m.TeamB != null ? m.TeamB.Name : "Team B")
                    : "Draw"
            }).ToListAsync();
        return Ok(list);
    }

    [HttpPost("/api/matches")]
    public async Task<ActionResult<MatchDto>> CreateMatch([FromBody] MatchDto dto)
    {
        if (dto.TeamAId == dto.TeamBId)
            return BadRequest("Team A and Team B must be different.");

        var entity = new Match
        {
            TournamentId = dto.TournamentId,
            TeamAId = dto.TeamAId,
            TeamBId = dto.TeamBId,
            ScoreA = dto.ScoreA,
            ScoreB = dto.ScoreB,
            ScheduledAt = dto.ScheduledAt,
            Status = dto.Status
        };
        _db.Matches.Add(entity);
        await _db.SaveChangesAsync();
        dto.Id = entity.Id;
        return Ok(dto);
    }

    [HttpPut("/api/matches/{id:int}")]
    public async Task<IActionResult> UpdateMatch(int id, [FromBody] MatchDto dto)
    {
        var entity = await _db.Matches.FindAsync(id);
        if (entity == null) return NotFound();
        if (dto.TeamAId == dto.TeamBId)
            return BadRequest("Team A and Team B must be different.");

        entity.TournamentId = dto.TournamentId;
        entity.TeamAId = dto.TeamAId;
        entity.TeamBId = dto.TeamBId;
        entity.ScoreA = dto.ScoreA;
        entity.ScoreB = dto.ScoreB;
        entity.ScheduledAt = dto.ScheduledAt;
        entity.Status = dto.Status;
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("/api/matches/{id:int}")]
    public async Task<IActionResult> DeleteMatch(int id)
    {
        var entity = await _db.Matches.FindAsync(id);
        if (entity == null) return NotFound();
        _db.Matches.Remove(entity);
        await _db.SaveChangesAsync();
        return NoContent();
    }
}
