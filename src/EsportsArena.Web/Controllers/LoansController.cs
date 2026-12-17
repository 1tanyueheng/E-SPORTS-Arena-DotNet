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
public class LoansController : Controller
{
    private readonly AppDbContext _db;

    public LoansController(AppDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        var query = _db.GearLoans
            .Include(l => l.GearItem)
            .Include(l => l.Player)
            .AsQueryable();

        if (!User.IsOrganizer())
        {
            var myId = User.GetPlayerId();
            query = query.Where(l => l.PlayerId == myId);
        }

        var loans = await query.OrderByDescending(l => l.BorrowedAt).ToListAsync();
        return View(loans);
    }

    public async Task<IActionResult> Create()
    {
        var myId = User.GetPlayerId();
        await PopulateDropdowns(null, User.IsOrganizer() ? null : myId);
        return View(new GearLoan
        {
            PlayerId = myId,
            BorrowedAt = DateTime.Now,
            DueAt = DateTime.Now.AddDays(2)
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(GearLoan loan)
    {
        if (!User.IsOrganizer())
        {
            loan.PlayerId = User.GetPlayerId();
            loan.Status = LoanStatus.Active;
        }

        var gear = await _db.GearItems.FindAsync(loan.GearItemId);
        if (gear == null)
        {
            ModelState.AddModelError(nameof(GearLoan.GearItemId), "Selected gear does not exist.");
        }
        else if (loan.Status != LoanStatus.Returned && gear.AvailableQuantity < loan.Quantity)
        {
            ModelState.AddModelError(nameof(GearLoan.Quantity), $"Only {gear.AvailableQuantity} unit(s) currently available.");
        }

        if (ModelState.IsValid && gear != null)
        {
            if (loan.Status != LoanStatus.Returned)
            {
                gear.AvailableQuantity -= loan.Quantity;
            }
            else
            {
                loan.ReturnedAt ??= DateTime.Now;
            }

            _db.GearLoans.Add(loan);
            await _db.SaveChangesAsync();
            TempData["Success"] = $"Loan recorded for '{gear.Name}'.";
            return RedirectToAction(nameof(Index));
        }

        await PopulateDropdowns(loan.GearItemId, loan.PlayerId);
        return View(loan);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ReturnGear(int id)
    {
        var loan = await _db.GearLoans.Include(l => l.GearItem).FirstOrDefaultAsync(l => l.Id == id);
        if (loan == null) return NotFound();

        if (!User.IsOrganizer() && loan.PlayerId != User.GetPlayerId()) return Forbid();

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
            TempData["Success"] = $"Marked '{loan.GearItem?.Name}' as returned.";
        }

        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Organizer")]
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();
        var loan = await _db.GearLoans
            .Include(l => l.GearItem)
            .Include(l => l.Player)
            .FirstOrDefaultAsync(l => l.Id == id);
        if (loan == null) return NotFound();
        return View(loan);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Organizer")]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var loan = await _db.GearLoans.Include(l => l.GearItem).FirstOrDefaultAsync(l => l.Id == id);
        if (loan != null)
        {
            if (loan.Status != LoanStatus.Returned && loan.GearItem != null)
            {
                loan.GearItem.AvailableQuantity = Math.Min(
                    loan.GearItem.TotalQuantity,
                    loan.GearItem.AvailableQuantity + loan.Quantity);
            }
            _db.GearLoans.Remove(loan);
            await _db.SaveChangesAsync();
            TempData["Success"] = "Loan record deleted.";
        }
        return RedirectToAction(nameof(Index));
    }

    private async Task PopulateDropdowns(int? gearId = null, int? playerId = null)
    {
        ViewBag.GearItemId = new SelectList(
            await _db.GearItems.OrderBy(g => g.Name).ToListAsync(),
            "Id", "Name", gearId);
        ViewBag.PlayerId = new SelectList(
            await _db.Players.OrderBy(p => p.InGameName).ToListAsync(),
            "Id", "InGameName", playerId);
    }
}
