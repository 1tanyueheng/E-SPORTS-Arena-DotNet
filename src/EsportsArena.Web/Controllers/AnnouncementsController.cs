using EsportsArena.Web.Data;
using EsportsArena.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EsportsArena.Web.Controllers;

[Authorize]
public class AnnouncementsController : Controller
{
    private readonly AppDbContext _db;

    public AnnouncementsController(AppDbContext db) => _db = db;

    public async Task<IActionResult> Index()
    {
        var items = await _db.Announcements
            .OrderByDescending(a => a.IsPinned)
            .ThenByDescending(a => a.PostedAt)
            .ToListAsync();
        return View(items);
    }

    [Authorize(Roles = "Organizer")]
    public IActionResult Create()
    {
        return View(new Announcement { PostedBy = User.Identity?.Name ?? "KOSISWA_Admin" });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Organizer")]
    public async Task<IActionResult> Create(Announcement item)
    {
        if (ModelState.IsValid)
        {
            item.PostedAt = DateTime.Now;
            item.PostedBy = User.Identity?.Name ?? "KOSISWA_Admin";
            _db.Announcements.Add(item);
            await _db.SaveChangesAsync();
            TempData["Success"] = "Announcement published.";
            return RedirectToAction(nameof(Index));
        }
        return View(item);
    }

    [Authorize(Roles = "Organizer")]
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();
        var item = await _db.Announcements.FindAsync(id);
        return item == null ? NotFound() : View(item);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Organizer")]
    public async Task<IActionResult> Edit(int id, Announcement item)
    {
        if (id != item.Id) return NotFound();
        if (ModelState.IsValid)
        {
            _db.Update(item);
            await _db.SaveChangesAsync();
            TempData["Success"] = "Announcement updated.";
            return RedirectToAction(nameof(Index));
        }
        return View(item);
    }

    [Authorize(Roles = "Organizer")]
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();
        var item = await _db.Announcements.FindAsync(id);
        return item == null ? NotFound() : View(item);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Organizer")]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var item = await _db.Announcements.FindAsync(id);
        if (item != null)
        {
            _db.Announcements.Remove(item);
            await _db.SaveChangesAsync();
            TempData["Success"] = "Announcement deleted.";
        }
        return RedirectToAction(nameof(Index));
    }
}
