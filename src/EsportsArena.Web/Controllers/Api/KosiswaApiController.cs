using EsportsArena.Shared;
using EsportsArena.Web.Data;
using EsportsArena.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EsportsArena.Web.Controllers.Api;

[ApiController]
public class KosiswaApiController : ControllerBase
{
    private readonly AppDbContext _db;

    public KosiswaApiController(AppDbContext db) => _db = db;

    // --- Games ---
    [HttpGet("/api/games")]
    public async Task<ActionResult<List<GameDto>>> GetGames()
        => Ok(await _db.Games.OrderBy(g => g.Platform).ThenBy(g => g.Title).Select(g => new GameDto
        {
            Id = g.Id,
            Title = g.Title,
            Genre = g.Genre,
            Platform = g.Platform,
            MaxPlayersPerStation = g.MaxPlayersPerStation,
            IsAvailable = g.IsAvailable
        }).ToListAsync());

    [HttpPost("/api/games")]
    public async Task<ActionResult<GameDto>> CreateGame([FromBody] GameDto dto)
    {
        var entity = new Game
        {
            Title = dto.Title,
            Genre = dto.Genre,
            Platform = dto.Platform,
            MaxPlayersPerStation = dto.MaxPlayersPerStation,
            IsAvailable = dto.IsAvailable
        };
        _db.Games.Add(entity);
        await _db.SaveChangesAsync();
        dto.Id = entity.Id;
        return Ok(dto);
    }

    [HttpPut("/api/games/{id:int}")]
    public async Task<IActionResult> UpdateGame(int id, [FromBody] GameDto dto)
    {
        var entity = await _db.Games.FindAsync(id);
        if (entity == null) return NotFound();
        entity.Title = dto.Title;
        entity.Genre = dto.Genre;
        entity.Platform = dto.Platform;
        entity.MaxPlayersPerStation = dto.MaxPlayersPerStation;
        entity.IsAvailable = dto.IsAvailable;
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("/api/games/{id:int}")]
    public async Task<IActionResult> DeleteGame(int id)
    {
        var entity = await _db.Games.FindAsync(id);
        if (entity == null) return NotFound();
        _db.Games.Remove(entity);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    // --- Maintenance ---
    [HttpGet("/api/maintenance")]
    public async Task<ActionResult<List<MaintenanceLogDto>>> GetMaintenance()
        => Ok(await _db.MaintenanceLogs.Include(m => m.GamingStation).OrderByDescending(m => m.ReportedAt)
            .Select(m => new MaintenanceLogDto
            {
                Id = m.Id,
                GamingStationId = m.GamingStationId,
                StationCode = m.GamingStation != null ? m.GamingStation.StationCode : "",
                IssueDescription = m.IssueDescription,
                ReportedAt = m.ReportedAt,
                ResolvedAt = m.ResolvedAt,
                Status = m.Status
            }).ToListAsync());

    [HttpPost("/api/maintenance")]
    public async Task<ActionResult<MaintenanceLogDto>> CreateMaintenance([FromBody] MaintenanceLogDto dto)
    {
        var station = await _db.GamingStations.FindAsync(dto.GamingStationId);
        if (station == null) return BadRequest("Station not found.");
        if (dto.Status != MaintenanceStatus.Resolved)
            station.Status = StationStatus.Maintenance;

        var entity = new MaintenanceLog
        {
            GamingStationId = dto.GamingStationId,
            IssueDescription = dto.IssueDescription,
            ReportedAt = DateTime.Now,
            Status = dto.Status
        };
        _db.MaintenanceLogs.Add(entity);
        await _db.SaveChangesAsync();
        dto.Id = entity.Id;
        return Ok(dto);
    }

    [HttpPost("/api/maintenance/{id:int}/resolve")]
    public async Task<IActionResult> ResolveMaintenance(int id)
    {
        var log = await _db.MaintenanceLogs.Include(m => m.GamingStation).FirstOrDefaultAsync(m => m.Id == id);
        if (log == null) return NotFound();
        log.Status = MaintenanceStatus.Resolved;
        log.ResolvedAt = DateTime.Now;
        if (log.GamingStation != null) log.GamingStation.Status = StationStatus.Available;
        await _db.SaveChangesAsync();
        return NoContent();
    }

    // --- Worker Shifts ---
    [HttpGet("/api/shifts")]
    public async Task<ActionResult<List<WorkerShiftDto>>> GetShifts()
        => Ok(await _db.WorkerShifts.Include(w => w.Worker).OrderByDescending(w => w.ShiftDate)
            .Select(w => new WorkerShiftDto
            {
                Id = w.Id,
                WorkerId = w.WorkerId,
                WorkerName = w.Worker != null ? w.Worker.InGameName : "",
                ShiftDate = w.ShiftDate,
                StartTime = w.StartTime,
                EndTime = w.EndTime,
                Notes = w.Notes,
                ApprovalStatus = w.ApprovalStatus
            }).ToListAsync());

    [HttpPost("/api/shifts")]
    public async Task<ActionResult<WorkerShiftDto>> CreateShift([FromBody] WorkerShiftDto dto)
    {
        if (dto.EndTime <= dto.StartTime) return BadRequest("End time must be after start time.");
        var entity = new WorkerShift
        {
            WorkerId = dto.WorkerId,
            ShiftDate = dto.ShiftDate,
            StartTime = dto.StartTime,
            EndTime = dto.EndTime,
            Notes = dto.Notes,
            ApprovalStatus = ShiftApprovalStatus.Pending
        };
        _db.WorkerShifts.Add(entity);
        await _db.SaveChangesAsync();
        dto.Id = entity.Id;
        return Ok(dto);
    }

    [HttpPost("/api/shifts/{id:int}/approve")]
    public async Task<IActionResult> ApproveShift(int id, [FromQuery] ShiftApprovalStatus status = ShiftApprovalStatus.Approved)
    {
        var entity = await _db.WorkerShifts.FindAsync(id);
        if (entity == null) return NotFound();
        entity.ApprovalStatus = status;
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("/api/shifts/{id:int}")]
    public async Task<IActionResult> DeleteShift(int id)
    {
        var entity = await _db.WorkerShifts.FindAsync(id);
        if (entity == null) return NotFound();
        _db.WorkerShifts.Remove(entity);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    // --- Announcements ---
    [HttpGet("/api/announcements")]
    public async Task<ActionResult<List<AnnouncementDto>>> GetAnnouncements()
        => Ok(await _db.Announcements.OrderByDescending(a => a.IsPinned).ThenByDescending(a => a.PostedAt)
            .Select(a => new AnnouncementDto
            {
                Id = a.Id,
                Title = a.Title,
                Message = a.Message,
                Category = a.Category,
                PostedAt = a.PostedAt,
                PostedBy = a.PostedBy,
                IsPinned = a.IsPinned
            }).ToListAsync());

    [HttpPost("/api/announcements")]
    public async Task<ActionResult<AnnouncementDto>> CreateAnnouncement([FromBody] AnnouncementDto dto)
    {
        var entity = new Announcement
        {
            Title = dto.Title,
            Message = dto.Message,
            Category = dto.Category,
            PostedAt = DateTime.Now,
            PostedBy = string.IsNullOrWhiteSpace(dto.PostedBy) ? "KOSISWA_Admin" : dto.PostedBy,
            IsPinned = dto.IsPinned
        };
        _db.Announcements.Add(entity);
        await _db.SaveChangesAsync();
        dto.Id = entity.Id;
        return Ok(dto);
    }

    [HttpDelete("/api/announcements/{id:int}")]
    public async Task<IActionResult> DeleteAnnouncement(int id)
    {
        var entity = await _db.Announcements.FindAsync(id);
        if (entity == null) return NotFound();
        _db.Announcements.Remove(entity);
        await _db.SaveChangesAsync();
        return NoContent();
    }
}
