using EsportsArena.Shared;
using EsportsArena.Web.Data;
using EsportsArena.Web.Models;
using EsportsArena.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EsportsArena.Web.Controllers;

[Authorize(Roles = "Organizer,Worker")]
public class WorkersController : Controller
{
    private readonly AppDbContext _db;

    public WorkersController(AppDbContext db) => _db = db;

    public async Task<IActionResult> Index()
    {
        var workers = await _db.Players
            .Where(p => p.Role == UserRole.Worker)
            .OrderBy(p => p.InGameName)
            .ToListAsync();

        var shiftsQuery = _db.WorkerShifts.Include(s => s.Worker).AsQueryable();
        if (User.IsWorker())
        {
            var myId = User.GetPlayerId();
            shiftsQuery = shiftsQuery.Where(s => s.WorkerId == myId);
        }

        ViewBag.Workers = workers;
        ViewBag.ConfirmedBookings = await _db.StationBookings
            .Include(b => b.GamingStation)
            .Include(b => b.Player)
            .Where(b => b.Status == BookingStatus.Confirmed || b.Status == BookingStatus.CheckedIn)
            .OrderBy(b => b.StartTime)
            .Take(12)
            .ToListAsync();

        var shifts = await shiftsQuery.OrderByDescending(s => s.ShiftDate).ToListAsync();
        return View(shifts);
    }

    [Authorize(Roles = "Organizer,Worker")]
    public async Task<IActionResult> SubmitAvailability()
    {
        ViewBag.Workers = await _db.Players
            .Where(p => p.Role == UserRole.Worker && p.IsActive)
            .OrderBy(p => p.InGameName)
            .ToListAsync();

        return View(new WorkerShift
        {
            WorkerId = User.IsWorker() ? User.GetPlayerId() : 0,
            ShiftDate = DateTime.Today.AddDays(1),
            StartTime = new TimeSpan(20, 0, 0),
            EndTime = new TimeSpan(23, 45, 0)
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Organizer,Worker")]
    public async Task<IActionResult> SubmitAvailability(WorkerShift shift)
    {
        if (User.IsWorker())
        {
            shift.WorkerId = User.GetPlayerId();
            shift.ApprovalStatus = ShiftApprovalStatus.Pending;
        }

        if (shift.EndTime <= shift.StartTime)
        {
            ModelState.AddModelError(nameof(WorkerShift.EndTime), "End time must be after start time.");
        }

        if (ModelState.IsValid)
        {
            _db.WorkerShifts.Add(shift);
            await _db.SaveChangesAsync();
            TempData["Success"] = "Availability shift submitted for KOSISWA Admin approval.";
            return RedirectToAction(nameof(Index));
        }

        ViewBag.Workers = await _db.Players
            .Where(p => p.Role == UserRole.Worker && p.IsActive)
            .OrderBy(p => p.InGameName)
            .ToListAsync();
        return View(shift);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Organizer")]
    public async Task<IActionResult> UpdateApproval(int id, ShiftApprovalStatus status)
    {
        var shift = await _db.WorkerShifts.FindAsync(id);
        if (shift == null) return NotFound();

        shift.ApprovalStatus = status;
        await _db.SaveChangesAsync();
        TempData["Success"] = $"Shift marked as {status}.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Organizer,Worker")]
    public async Task<IActionResult> DeleteShift(int id)
    {
        var shift = await _db.WorkerShifts.FindAsync(id);
        if (shift == null) return NotFound();

        if (User.IsWorker() && shift.WorkerId != User.GetPlayerId()) return Forbid();

        _db.WorkerShifts.Remove(shift);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Shift availability removed.";
        return RedirectToAction(nameof(Index));
    }
}
