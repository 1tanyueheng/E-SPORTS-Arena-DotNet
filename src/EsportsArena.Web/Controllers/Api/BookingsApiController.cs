using EsportsArena.Shared;
using EsportsArena.Web.Data;
using EsportsArena.Web.Models;
using EsportsArena.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EsportsArena.Web.Controllers.Api;

[ApiController]
[Route("api/bookings")]
public class BookingsApiController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly ArenaService _arena;

    public BookingsApiController(AppDbContext db, ArenaService arena)
    {
        _db = db;
        _arena = arena;
    }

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

    [HttpGet("/api/stations")]
    public async Task<ActionResult<List<GamingStationDto>>> GetStations()
    {
        var items = await _db.GamingStations
            .OrderBy(s => s.StationCode)
            .Select(s => new GamingStationDto
            {
                Id = s.Id,
                StationCode = s.StationCode,
                Zone = s.Zone,
                HardwareSpecs = s.HardwareSpecs,
                Status = s.Status
            }).ToListAsync();
        return Ok(items);
    }

    [HttpGet]
    public async Task<ActionResult<List<StationBookingDto>>> GetAll()
    {
        var (callerId, isOrganizer) = await GetCallerAsync();
        var query = _db.StationBookings
            .Include(b => b.GamingStation)
            .Include(b => b.Player)
            .AsQueryable();

        if (!isOrganizer && callerId.HasValue)
        {
            query = query.Where(b => b.PlayerId == callerId.Value);
        }

        var items = await query
            .OrderByDescending(b => b.StartTime)
            .Select(b => new StationBookingDto
            {
                Id = b.Id,
                GamingStationId = b.GamingStationId,
                StationCode = b.GamingStation != null ? b.GamingStation.StationCode : "",
                PlayerId = b.PlayerId,
                PlayerIgn = b.Player != null ? b.Player.InGameName : "",
                Purpose = b.Purpose,
                StartTime = b.StartTime,
                EndTime = b.EndTime,
                Status = b.Status,
                BookingCode = b.BookingCode
            }).ToListAsync();
        return Ok(items);
    }

    [HttpPost]
    public async Task<ActionResult<StationBookingDto>> Create([FromBody] StationBookingDto dto)
    {
        var (callerId, isOrganizer) = await GetCallerAsync();
        if (!isOrganizer && callerId.HasValue)
        {
            dto.PlayerId = callerId.Value;
            if (dto.Status == BookingStatus.CheckedIn) dto.Status = BookingStatus.Confirmed;
        }

        if (dto.EndTime <= dto.StartTime)
            return BadRequest("End time must be after start time.");

        var station = await _db.GamingStations.FindAsync(dto.GamingStationId);
        if (station == null) return BadRequest("Gaming station not found.");
        if (station.Status == StationStatus.Maintenance)
            return BadRequest("Selected station is under maintenance.");

        if (dto.Status != BookingStatus.Cancelled &&
            await _arena.HasBookingConflictAsync(dto.GamingStationId, dto.StartTime, dto.EndTime))
        {
            return Conflict("Double-booking conflict: overlapping reservation exists for this station.");
        }

        var code = string.IsNullOrWhiteSpace(dto.BookingCode)
            ? $"ESP-{DateTime.Now:yyyy}-{Random.Shared.Next(1000, 9999)}"
            : dto.BookingCode;

        var entity = new StationBooking
        {
            GamingStationId = dto.GamingStationId,
            PlayerId = dto.PlayerId,
            Purpose = dto.Purpose,
            StartTime = dto.StartTime,
            EndTime = dto.EndTime,
            Status = dto.Status,
            BookingCode = code
        };
        _db.StationBookings.Add(entity);
        await _db.SaveChangesAsync();

        dto.Id = entity.Id;
        dto.BookingCode = code;
        return CreatedAtAction(nameof(GetAll), new { id = entity.Id }, dto);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] StationBookingDto dto)
    {
        var (callerId, isOrganizer) = await GetCallerAsync();
        var entity = await _db.StationBookings.FindAsync(id);
        if (entity == null) return NotFound();

        if (!isOrganizer && callerId.HasValue && entity.PlayerId != callerId.Value)
            return StatusCode(403, "You can only update your own bookings.");

        if (!isOrganizer)
        {
            dto.PlayerId = entity.PlayerId;
            if (dto.Status == BookingStatus.CheckedIn && entity.Status != BookingStatus.CheckedIn)
                dto.Status = BookingStatus.Confirmed;
        }

        if (dto.EndTime <= dto.StartTime)
            return BadRequest("End time must be after start time.");

        if (dto.Status != BookingStatus.Cancelled &&
            await _arena.HasBookingConflictAsync(dto.GamingStationId, dto.StartTime, dto.EndTime, id))
        {
            return Conflict("Double-booking conflict: overlapping reservation exists.");
        }

        entity.GamingStationId = dto.GamingStationId;
        entity.PlayerId = dto.PlayerId;
        entity.Purpose = dto.Purpose;
        entity.StartTime = dto.StartTime;
        entity.EndTime = dto.EndTime;
        entity.Status = dto.Status;
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var (callerId, isOrganizer) = await GetCallerAsync();
        var entity = await _db.StationBookings.FindAsync(id);
        if (entity == null) return NotFound();

        if (!isOrganizer && callerId.HasValue && entity.PlayerId != callerId.Value)
            return StatusCode(403, "You can only delete your own bookings.");

        _db.StationBookings.Remove(entity);
        await _db.SaveChangesAsync();
        return NoContent();
    }
}
