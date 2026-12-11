using InventoryMvcApp.Data;
using InventoryMvcApp.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace InventoryMvcApp.Controllers;

public class BorrowersController : Controller
{
    private readonly InventoryDbContext _context;
    public BorrowersController(InventoryDbContext context) => _context = context;

    // READ
    public async Task<IActionResult> Index()
    {
        var borrowers = await _context.Borrowers
            .Include(b => b.BorrowRecords)
            .OrderBy(b => b.FullName)
            .ToListAsync();
        return View(borrowers);
    }

    // CREATE
    public IActionResult Create() => View();

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Borrower borrower)
    {
        if (await _context.Borrowers.AnyAsync(b => b.IdNumber == borrower.IdNumber))
            ModelState.AddModelError(nameof(Borrower.IdNumber), "This ID number is already registered.");

        if (!ModelState.IsValid) return View(borrower);

        _context.Borrowers.Add(borrower);
        await _context.SaveChangesAsync();
        TempData["Success"] = $"Borrower {borrower.FullName} was added.";
        return RedirectToAction(nameof(Index));
    }

    // UPDATE
    public async Task<IActionResult> Edit(int id)
    {
        var borrower = await _context.Borrowers.FindAsync(id);
        return borrower == null ? NotFound() : View(borrower);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Borrower borrower)
    {
        if (id != borrower.Id) return BadRequest();

        if (await _context.Borrowers.AnyAsync(b => b.IdNumber == borrower.IdNumber && b.Id != id))
            ModelState.AddModelError(nameof(Borrower.IdNumber), "This ID number is already registered.");

        if (!ModelState.IsValid) return View(borrower);

        _context.Borrowers.Update(borrower);
        await _context.SaveChangesAsync();
        TempData["Success"] = $"Borrower {borrower.FullName} was updated.";
        return RedirectToAction(nameof(Index));
    }

    // DELETE
    public async Task<IActionResult> Delete(int id)
    {
        var borrower = await _context.Borrowers
            .Include(b => b.BorrowRecords)
            .FirstOrDefaultAsync(b => b.Id == id);
        return borrower == null ? NotFound() : View(borrower);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var borrower = await _context.Borrowers
            .Include(b => b.BorrowRecords)
            .FirstOrDefaultAsync(b => b.Id == id);
        if (borrower == null) return NotFound();

        if (borrower.BorrowRecords.Any())
        {
            ModelState.AddModelError(string.Empty,
                "Cannot delete this borrower because they have borrowing records.");
            return View("Delete", borrower);
        }

        _context.Borrowers.Remove(borrower);
        await _context.SaveChangesAsync();
        TempData["Success"] = $"Borrower {borrower.FullName} was deleted.";
        return RedirectToAction(nameof(Index));
    }
}
