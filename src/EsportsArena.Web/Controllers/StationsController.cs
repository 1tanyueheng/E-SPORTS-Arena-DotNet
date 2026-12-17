using EsportsArena.Web.Data;
using EsportsArena.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EsportsArena.Web.Controllers;

[Authorize]
public class StationsController : Controller
{
    private readonly AppDbContext _db;

    public StationsController(AppDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        var stations = await _db.GamingStations
            .Include(s => s.Bookings)
            .OrderBy(s => s.StationCode)
            .ToListAsync();
        return View(stations);
    }

    [Authorize(Roles = "Organizer")]
    public IActionResult Create() => View(new GamingStation());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(GamingStation station)
    {
        station.StationCode = station.StationCode.Trim().ToUpperInvariant();
        if (await _db.GamingStations.AnyAsync(s => s.StationCode == station.StationCode))
        {
            ModelState.AddModelError(nameof(GamingStation.StationCode), "Station code must be unique.");
        }

        if (ModelState.IsValid)
        {
            _db.GamingStations.Add(station);
            await _db.SaveChangesAsync();
            TempData["Success"] = $"Station '{station.StationCode}' added.";
            return RedirectToAction(nameof(Index));
        }
        return View(station);
    }

    [Authorize(Roles = "Organizer")]
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();
        var station = await _db.GamingStations.FindAsync(id);
        if (station == null) return NotFound();
        return View(station);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, GamingStation station)
    {
        if (id != station.Id) return NotFound();
        station.StationCode = station.StationCode.Trim().ToUpperInvariant();

        if (await _db.GamingStations.AnyAsync(s => s.StationCode == station.StationCode && s.Id != id))
        {
            ModelState.AddModelError(nameof(GamingStation.StationCode), "Another station uses this code.");
        }

        if (ModelState.IsValid)
        {
            _db.Update(station);
            await _db.SaveChangesAsync();
            TempData["Success"] = $"Station '{station.StationCode}' updated.";
            return RedirectToAction(nameof(Index));
        }
        return View(station);
    }

    [Authorize(Roles = "Organizer")]
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();
        var station = await _db.GamingStations.FirstOrDefaultAsync(s => s.Id == id);
        if (station == null) return NotFound();
        return View(station);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var station = await _db.GamingStations.FindAsync(id);
        if (station != null)
        {
            _db.GamingStations.Remove(station);
            await _db.SaveChangesAsync();
            TempData["Success"] = $"Station '{station.StationCode}' deleted.";
        }
        return RedirectToAction(nameof(Index));
    }
}
