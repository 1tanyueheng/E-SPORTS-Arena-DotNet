using System.Diagnostics;
using System.Security.Claims;
using EsportsArena.Shared;
using EsportsArena.Web.Data;
using EsportsArena.Web.Models;
using EsportsArena.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EsportsArena.Web.Controllers;

public class HomeController : Controller
{
    private readonly ArenaService _arena;
    private readonly AppDbContext _db;

    public HomeController(ArenaService arena, AppDbContext db)
    {
        _arena = arena;
        _db = db;
    }

    [Authorize]
    public async Task<IActionResult> Index()
    {
        var summary = await _arena.GetDashboardSummaryAsync();
        var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        int.TryParse(userIdStr, out var playerId);

        if (User.IsInRole(nameof(UserRole.Organizer)))
        {
            return View(summary);
        }

        var player = await _db.Players
            .AsSplitQuery()
            .Include(p => p.Team).ThenInclude(t => t!.Players)
            .Include(p => p.Bookings).ThenInclude(b => b.GamingStation)
            .Include(p => p.GearLoans).ThenInclude(l => l.GearItem)
            .FirstOrDefaultAsync(p => p.Id == playerId);

        ViewBag.Summary = summary;

        if (User.IsInRole(nameof(UserRole.Worker)))
        {
            ViewBag.MyShifts = await _db.WorkerShifts
                .Where(w => w.WorkerId == playerId)
                .OrderByDescending(w => w.ShiftDate)
                .ToListAsync();
            ViewBag.ConfirmedBookings = await _db.StationBookings
                .Include(b => b.GamingStation)
                .Include(b => b.Player)
                .Where(b => b.Status == BookingStatus.Confirmed || b.Status == BookingStatus.CheckedIn)
                .OrderBy(b => b.StartTime)
                .Take(8)
                .ToListAsync();
            return View("WorkerPortal", player);
        }

        if (User.IsInRole(nameof(UserRole.Captain)))
        {
            return View("CaptainPortal", player);
        }

        return View("PlayerPortal", player);
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
