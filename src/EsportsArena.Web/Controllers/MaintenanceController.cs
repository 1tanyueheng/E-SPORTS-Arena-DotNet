using EsportsArena.Shared;
using EsportsArena.Web.Data;
using EsportsArena.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace EsportsArena.Web.Controllers;

[Authorize(Roles = "Organizer,Worker")]
public class MaintenanceController : Controller
{
    private readonly AppDbContext _db;

    public MaintenanceController(AppDbContext db) => _db = db;

    public async Task<IActionResult> Index()
    {
        var logs = await _db.MaintenanceLogs
            .Include(m => m.GamingStation)
            .OrderByDescending(m => m.ReportedAt)
            .ToListAsync();
        return View(logs);
    }

    [Authorize(Roles = "Organizer,Worker")]
    public async Task<IActionResult> Create()
    {
        ViewBag.GamingStationId = new SelectList(
            await _db.GamingStations.OrderBy(s => s.StationCode).ToListAsync(),
            "Id", "StationCode");
        return View(new MaintenanceLog());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Organizer,Worker")]
    public async Task<IActionResult> Create(MaintenanceLog log)
    {
        if (ModelState.IsValid)
        {
            log.ReportedAt = DateTime.Now;
            if (log.Status != MaintenanceStatus.Resolved)
            {
                var station = await _db.GamingStations.FindAsync(log.GamingStationId);
                if (station != null) station.Status = StationStatus.Maintenance;
            }
            else
            {
                log.ResolvedAt ??= DateTime.Now;
            }

            _db.MaintenanceLogs.Add(log);
            await _db.SaveChangesAsync();
            TempData["Success"] = "Maintenance ticket recorded.";
            return RedirectToAction(nameof(Index));
        }

        ViewBag.GamingStationId = new SelectList(
            await _db.GamingStations.OrderBy(s => s.StationCode).ToListAsync(),
            "Id", "StationCode", log.GamingStationId);
        return View(log);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Organizer,Worker")]
    public async Task<IActionResult> Resolve(int id)
    {
        var log = await _db.MaintenanceLogs.Include(m => m.GamingStation).FirstOrDefaultAsync(m => m.Id == id);
        if (log == null) return NotFound();

        log.Status = MaintenanceStatus.Resolved;
        log.ResolvedAt = DateTime.Now;
        if (log.GamingStation != null)
        {
            log.GamingStation.Status = StationStatus.Available;
        }
        await _db.SaveChangesAsync();
        TempData["Success"] = $"Station '{log.GamingStation?.StationCode}' marked Available.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Organizer")]
    public async Task<IActionResult> Delete(int id)
    {
        var log = await _db.MaintenanceLogs.FindAsync(id);
        if (log != null)
        {
            _db.MaintenanceLogs.Remove(log);
            await _db.SaveChangesAsync();
            TempData["Success"] = "Maintenance log deleted.";
        }
        return RedirectToAction(nameof(Index));
    }
}
