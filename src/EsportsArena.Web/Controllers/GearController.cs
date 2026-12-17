using EsportsArena.Web.Data;
using EsportsArena.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EsportsArena.Web.Controllers;

[Authorize]
public class GearController : Controller
{
    private readonly AppDbContext _db;

    public GearController(AppDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        var gear = await _db.GearItems.OrderBy(g => g.Category).ThenBy(g => g.Name).ToListAsync();
        return View(gear);
    }

    [Authorize(Roles = "Organizer")]
    public IActionResult Create() => View(new GearItem());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(GearItem item)
    {
        item.SerialCode = item.SerialCode.Trim().ToUpperInvariant();
        if (item.AvailableQuantity > item.TotalQuantity)
        {
            ModelState.AddModelError(nameof(GearItem.AvailableQuantity), "Available quantity cannot exceed total quantity.");
        }
        if (await _db.GearItems.AnyAsync(g => g.SerialCode == item.SerialCode))
        {
            ModelState.AddModelError(nameof(GearItem.SerialCode), "Serial code must be unique.");
        }

        if (ModelState.IsValid)
        {
            _db.GearItems.Add(item);
            await _db.SaveChangesAsync();
            TempData["Success"] = $"Gear '{item.Name}' added to inventory.";
            return RedirectToAction(nameof(Index));
        }
        return View(item);
    }

    [Authorize(Roles = "Organizer")]
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();
        var item = await _db.GearItems.FindAsync(id);
        if (item == null) return NotFound();
        return View(item);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, GearItem item)
    {
        if (id != item.Id) return NotFound();
        item.SerialCode = item.SerialCode.Trim().ToUpperInvariant();

        if (item.AvailableQuantity > item.TotalQuantity)
        {
            ModelState.AddModelError(nameof(GearItem.AvailableQuantity), "Available quantity cannot exceed total quantity.");
        }
        if (await _db.GearItems.AnyAsync(g => g.SerialCode == item.SerialCode && g.Id != id))
        {
            ModelState.AddModelError(nameof(GearItem.SerialCode), "Another item uses this serial code.");
        }

        if (ModelState.IsValid)
        {
            _db.Update(item);
            await _db.SaveChangesAsync();
            TempData["Success"] = $"Gear '{item.Name}' updated.";
            return RedirectToAction(nameof(Index));
        }
        return View(item);
    }

    [Authorize(Roles = "Organizer")]
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();
        var item = await _db.GearItems.FirstOrDefaultAsync(g => g.Id == id);
        if (item == null) return NotFound();
        return View(item);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var item = await _db.GearItems.FindAsync(id);
        if (item != null)
        {
            _db.GearItems.Remove(item);
            await _db.SaveChangesAsync();
            TempData["Success"] = $"Gear '{item.Name}' removed.";
        }
        return RedirectToAction(nameof(Index));
    }
}
