using EsportsArena.Shared;
using EsportsArena.Web.Data;
using EsportsArena.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EsportsArena.Web.Controllers.Api;

[ApiController]
[Route("api/gear")]
public class GearApiController : ControllerBase
{
    private readonly AppDbContext _db;
    public GearApiController(AppDbContext db) => _db = db;

    [HttpGet]
    public async Task<ActionResult<List<GearItemDto>>> GetAll()
    {
        var items = await _db.GearItems
            .OrderBy(g => g.Category).ThenBy(g => g.Name)
            .Select(g => new GearItemDto
            {
                Id = g.Id,
                Name = g.Name,
                Category = g.Category,
                SerialCode = g.SerialCode,
                Condition = g.Condition,
                TotalQuantity = g.TotalQuantity,
                AvailableQuantity = g.AvailableQuantity
            }).ToListAsync();
        return Ok(items);
    }

    [HttpPost]
    public async Task<ActionResult<GearItemDto>> Create([FromBody] GearItemDto dto)
    {
        var serial = dto.SerialCode.Trim().ToUpperInvariant();
        if (await _db.GearItems.AnyAsync(g => g.SerialCode == serial))
            return BadRequest("Serial code must be unique.");

        var entity = new GearItem
        {
            Name = dto.Name,
            Category = dto.Category,
            SerialCode = serial,
            Condition = dto.Condition,
            TotalQuantity = dto.TotalQuantity,
            AvailableQuantity = Math.Min(dto.AvailableQuantity, dto.TotalQuantity)
        };
        _db.GearItems.Add(entity);
        await _db.SaveChangesAsync();
        dto.Id = entity.Id;
        return CreatedAtAction(nameof(GetAll), new { id = entity.Id }, dto);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] GearItemDto dto)
    {
        var entity = await _db.GearItems.FindAsync(id);
        if (entity == null) return NotFound();

        entity.Name = dto.Name;
        entity.Category = dto.Category;
        entity.SerialCode = dto.SerialCode.Trim().ToUpperInvariant();
        entity.Condition = dto.Condition;
        entity.TotalQuantity = dto.TotalQuantity;
        entity.AvailableQuantity = Math.Min(dto.AvailableQuantity, dto.TotalQuantity);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var entity = await _db.GearItems.FindAsync(id);
        if (entity == null) return NotFound();
        _db.GearItems.Remove(entity);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpGet("/api/loans")]
    public async Task<ActionResult<List<GearLoanDto>>> GetLoans()
    {
        var items = await _db.GearLoans
            .Include(l => l.GearItem)
            .Include(l => l.Player)
            .OrderByDescending(l => l.BorrowedAt)
            .Select(l => new GearLoanDto
            {
                Id = l.Id,
                GearItemId = l.GearItemId,
                GearName = l.GearItem != null ? l.GearItem.Name : "",
                PlayerId = l.PlayerId,
                PlayerIgn = l.Player != null ? l.Player.InGameName : "",
                Quantity = l.Quantity,
                BorrowedAt = l.BorrowedAt,
                DueAt = l.DueAt,
                ReturnedAt = l.ReturnedAt,
                Status = l.Status
            }).ToListAsync();
        return Ok(items);
    }

    [HttpPost("/api/loans")]
    public async Task<ActionResult<GearLoanDto>> CreateLoan([FromBody] GearLoanDto dto)
    {
        var gear = await _db.GearItems.FindAsync(dto.GearItemId);
        if (gear == null) return BadRequest("Gear item not found.");
        if (gear.AvailableQuantity < dto.Quantity)
            return BadRequest($"Only {gear.AvailableQuantity} unit(s) available.");

        gear.AvailableQuantity -= dto.Quantity;
        var entity = new GearLoan
        {
            GearItemId = dto.GearItemId,
            PlayerId = dto.PlayerId,
            Quantity = dto.Quantity,
            BorrowedAt = DateTime.Now,
            DueAt = dto.DueAt,
            Status = LoanStatus.Active
        };
        _db.GearLoans.Add(entity);
        await _db.SaveChangesAsync();
        dto.Id = entity.Id;
        return Ok(dto);
    }

    private async Task<bool> IsCallerOrganizerAsync()
    {
        if (!Request.Headers.TryGetValue("X-Arena-PlayerId", out var pidStr) ||
            !int.TryParse(pidStr, out var playerId))
        {
            return true;
        }

        var player = await _db.Players.AsNoTracking().FirstOrDefaultAsync(p => p.Id == playerId);
        return player?.Role == UserRole.Organizer;
    }

    [HttpPost("/api/loans/{id:int}/return")]
    public async Task<IActionResult> ReturnLoan(int id)
    {
        if (!await IsCallerOrganizerAsync())
            return StatusCode(403, "Only Organizers can mark borrowed gear as returned.");

        var loan = await _db.GearLoans.Include(l => l.GearItem).FirstOrDefaultAsync(l => l.Id == id);
        if (loan == null) return NotFound();
        if (loan.Status != LoanStatus.Returned)
        {
            loan.Status = LoanStatus.Returned;
            loan.ReturnedAt = DateTime.Now;
            if (loan.GearItem != null)
            {
                loan.GearItem.AvailableQuantity = Math.Min(
                    loan.GearItem.TotalQuantity,
                    loan.GearItem.AvailableQuantity + loan.Quantity);
            }
            await _db.SaveChangesAsync();
        }
        return NoContent();
    }
}
