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
        if (User.IsInRole(nameof(UserRole.Organizer)))
        {
            return View(await _arena.GetDashboardSummaryAsync());
        }

        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var playerId);
        var portal = _db.Players
            .Where(p => p.Id == playerId)
            .AsSplitQuery()
            .Include(p => p.Bookings).ThenInclude(b => b.GamingStation);

        if (User.IsInRole(nameof(UserRole.Captain)))
        {
            var captain = await portal.AsNoTrackingWithIdentityResolution()
                .Include(p => p.Team).ThenInclude(t => t!.Players)
                .FirstOrDefaultAsync();
            ViewBag.TopStandings = await _arena.GetTopStandingsAsync();
            return View("CaptainPortal", captain);
        }

        var player = await portal.AsNoTracking()
            .Include(p => p.Team)
            .Include(p => p.GearLoans).ThenInclude(l => l.GearItem)
            .FirstOrDefaultAsync();
        ViewBag.RecentMatches = await _arena.GetRecentMatchesAsync();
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
