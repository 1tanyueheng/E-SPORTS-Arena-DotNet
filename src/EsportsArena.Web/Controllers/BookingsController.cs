using System.Text;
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
public class BookingsController : Controller
{
    private readonly AppDbContext _db;
    private readonly ArenaService _arena;

    public BookingsController(AppDbContext db, ArenaService arena)
    {
        _db = db;
        _arena = arena;
    }

    public async Task<IActionResult> Index()
    {
        var query = _db.StationBookings
            .Include(b => b.GamingStation)
            .Include(b => b.Player)
            .AsQueryable();

        if (!User.IsOrganizer())
        {
            var myId = User.GetPlayerId();
            query = query.Where(b => b.PlayerId == myId);
        }

        var bookings = await query.OrderByDescending(b => b.StartTime).ToListAsync();
        return View(bookings);
    }

    public async Task<IActionResult> Pass(int? id)
    {
        if (id == null) return NotFound();
        var booking = await _db.StationBookings
            .Include(b => b.GamingStation)
            .Include(b => b.Player)
            .FirstOrDefaultAsync(b => b.Id == id);

        if (booking == null) return NotFound();
        if (!User.IsOrganizer() && booking.PlayerId != User.GetPlayerId()) return Forbid();

        var qrPayload = $"ESPORTS-ARENA|PASS:{booking.BookingCode}|STATION:{booking.GamingStation?.StationCode}|PLAYER:{booking.Player?.InGameName}|START:{booking.StartTime:yyyy-MM-dd HH:mm}";
        ViewBag.QrSvg = ArenaService.GenerateQrSvg(qrPayload);
        return View(booking);
    }

    public async Task<IActionResult> ExportCsv()
    {
        var query = _db.StationBookings
            .Include(b => b.GamingStation)
            .Include(b => b.Player)
            .AsQueryable();

        if (!User.IsOrganizer())
        {
            var myId = User.GetPlayerId();
            query = query.Where(b => b.PlayerId == myId);
        }

        var bookings = await query.OrderByDescending(b => b.StartTime).ToListAsync();

        var sb = new StringBuilder();
        sb.AppendLine("BookingCode,Station,PlayerIGN,Purpose,StartTime,EndTime,Status");
        foreach (var b in bookings)
        {
            sb.AppendLine($"{b.BookingCode},{b.GamingStation?.StationCode},\"{b.Player?.InGameName}\",\"{b.Purpose}\",{b.StartTime:yyyy-MM-dd HH:mm},{b.EndTime:yyyy-MM-dd HH:mm},{b.Status}");
        }
        return File(Encoding.UTF8.GetBytes(sb.ToString()), "text/csv", "EsportsArena_Bookings.csv");
    }

    public async Task<IActionResult> Create(int? stationId = null)
    {
        var myId = User.GetPlayerId();
        await PopulateDropdowns(stationId, User.IsOrganizer() ? null : myId);
        return View(new StationBooking
        {
            GamingStationId = stationId ?? 0,
            PlayerId = myId,
            StartTime = DateTime.Now.AddHours(1),
            EndTime = DateTime.Now.AddHours(3),
            Status = BookingStatus.Confirmed,
            BookingCode = $"ESP-{DateTime.Now:yyyy}-{Random.Shared.Next(1000, 9999)}"
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(StationBooking booking)
    {
        // Players & Captains can only book for themselves and cannot self-check-in
        if (!User.IsOrganizer())
        {
            booking.PlayerId = User.GetPlayerId();
            if (booking.Status == BookingStatus.CheckedIn)
            {
                booking.Status = BookingStatus.Confirmed;
            }
        }

        if (booking.EndTime <= booking.StartTime)
        {
            ModelState.AddModelError(nameof(StationBooking.EndTime), "End time must be after start time.");
        }

        var station = await _db.GamingStations.FindAsync(booking.GamingStationId);
        if (station != null && station.Status == StationStatus.Maintenance)
        {
            ModelState.AddModelError(nameof(StationBooking.GamingStationId), "Selected gaming station is currently under maintenance.");
        }

        if (booking.Status != BookingStatus.Cancelled &&
            await _arena.HasBookingConflictAsync(booking.GamingStationId, booking.StartTime, booking.EndTime))
        {
            ModelState.AddModelError(string.Empty, "Double-booking conflict: this station already has an overlapping reservation in the selected time window.");
        }

        if (string.IsNullOrWhiteSpace(booking.BookingCode))
        {
            booking.BookingCode = $"ESP-{DateTime.Now:yyyy}-{Random.Shared.Next(1000, 9999)}";
        }

        if (ModelState.IsValid)
        {
            _db.StationBookings.Add(booking);
            await _db.SaveChangesAsync();
            TempData["Success"] = $"Booking '{booking.BookingCode}' confirmed.";
            return RedirectToAction(nameof(Index));
        }

        await PopulateDropdowns(booking.GamingStationId, booking.PlayerId);
        return View(booking);
    }

    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();
        var booking = await _db.StationBookings.FindAsync(id);
        if (booking == null) return NotFound();

        if (!User.IsOrganizer() && booking.PlayerId != User.GetPlayerId()) return Forbid();

        await PopulateDropdowns(booking.GamingStationId, booking.PlayerId);
        return View(booking);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, StationBooking formModel)
    {
        if (id != formModel.Id) return NotFound();

        var existing = await _db.StationBookings.FindAsync(id);
        if (existing == null) return NotFound();

        if (!User.IsOrganizer() && existing.PlayerId != User.GetPlayerId()) return Forbid();

        if (!User.IsOrganizer())
        {
            // Prevent reassigning booking to another player or self-checking in
            formModel.PlayerId = existing.PlayerId;
            if (formModel.Status == BookingStatus.CheckedIn && existing.Status != BookingStatus.CheckedIn)
            {
                formModel.Status = BookingStatus.Confirmed;
            }
        }

        if (formModel.EndTime <= formModel.StartTime)
        {
            ModelState.AddModelError(nameof(StationBooking.EndTime), "End time must be after start time.");
        }

        if (formModel.Status != BookingStatus.Cancelled &&
            await _arena.HasBookingConflictAsync(formModel.GamingStationId, formModel.StartTime, formModel.EndTime, id))
        {
            ModelState.AddModelError(string.Empty, "Double-booking conflict: another reservation overlaps this time window.");
        }

        if (ModelState.IsValid)
        {
            existing.GamingStationId = formModel.GamingStationId;
            existing.PlayerId = formModel.PlayerId;
            existing.Purpose = formModel.Purpose;
            existing.StartTime = formModel.StartTime;
            existing.EndTime = formModel.EndTime;
            existing.Status = formModel.Status;

            await _db.SaveChangesAsync();
            TempData["Success"] = $"Booking '{existing.BookingCode}' updated.";
            return RedirectToAction(nameof(Index));
        }

        await PopulateDropdowns(formModel.GamingStationId, formModel.PlayerId);
        return View(formModel);
    }

    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();
        var booking = await _db.StationBookings
            .Include(b => b.GamingStation)
            .Include(b => b.Player)
            .FirstOrDefaultAsync(b => b.Id == id);
        if (booking == null) return NotFound();

        if (!User.IsOrganizer() && booking.PlayerId != User.GetPlayerId()) return Forbid();

        return View(booking);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var booking = await _db.StationBookings.FindAsync(id);
        if (booking != null)
        {
            if (!User.IsOrganizer() && booking.PlayerId != User.GetPlayerId()) return Forbid();
            _db.StationBookings.Remove(booking);
            await _db.SaveChangesAsync();
            TempData["Success"] = $"Booking '{booking.BookingCode}' deleted.";
        }
        return RedirectToAction(nameof(Index));
    }

    private async Task PopulateDropdowns(int? stationId = null, int? playerId = null)
    {
        ViewBag.GamingStationId = new SelectList(
            await _db.GamingStations.OrderBy(s => s.StationCode).ToListAsync(),
            "Id", "StationCode", stationId);
        ViewBag.PlayerId = new SelectList(
            await _db.Players.OrderBy(p => p.InGameName).ToListAsync(),
            "Id", "InGameName", playerId);
    }
}
