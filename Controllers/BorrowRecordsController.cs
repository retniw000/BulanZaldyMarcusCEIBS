using InventoryMvcApp.Data;
using InventoryMvcApp.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace InventoryMvcApp.Controllers;

public class BorrowRecordsController : Controller
{
    private readonly InventoryDbContext _context;
    public BorrowRecordsController(InventoryDbContext context) => _context = context;

    // READ: all borrow records, optionally only active (not returned) ones
    public async Task<IActionResult> Index(string? status)
    {
        var query = _context.BorrowRecords
            .Include(r => r.Borrower)
            .Include(r => r.Equipment)
            .AsQueryable();

        if (status == "active") query = query.Where(r => !r.IsReturned);
        else if (status == "returned") query = query.Where(r => r.IsReturned);

        ViewBag.Status = status;
        return View(await query
            .OrderBy(r => r.IsReturned)
            .ThenByDescending(r => r.BorrowDate)
            .ThenByDescending(r => r.Id)
            .ToListAsync());
    }

    // CREATE (Borrow): validate condition and stock, then deduct stock
    public async Task<IActionResult> Create()
    {
        await LoadListsAsync();
        return View(new BorrowRecord());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(BorrowRecord record)
    {
        var equipment = await _context.Equipments.FindAsync(record.EquipmentId);
        var borrowerExists = await _context.Borrowers.AnyAsync(b => b.Id == record.BorrowerId);

        if (!borrowerExists)
            ModelState.AddModelError(nameof(BorrowRecord.BorrowerId), "Please select a borrower.");

        if (equipment == null)
        {
            ModelState.AddModelError(nameof(BorrowRecord.EquipmentId), "Please select equipment.");
        }
        else if (!equipment.IsOperational)
        {
            // Rule 1a: block borrowing equipment that is under repair
            ModelState.AddModelError(string.Empty,
                $"{equipment.ItemName} ({equipment.AssetTag}) is under repair and cannot be borrowed.");
        }
        else if (equipment.AvailableStock < record.Quantity)
        {
            // Rule 1b: block borrowing more than the available stock
            ModelState.AddModelError(string.Empty,
                $"Not enough stock: only {equipment.AvailableStock} unit(s) of {equipment.ItemName} " +
                $"are available, but {record.Quantity} were requested.");
        }

        if (!ModelState.IsValid)
        {
            await LoadListsAsync(record.BorrowerId, record.EquipmentId);
            return View(record);
        }

        // Rule 2: deduct the borrowed quantity from available stock
        equipment!.AvailableStock -= record.Quantity;
        record.IsReturned = false;
        _context.BorrowRecords.Add(record);
        await _context.SaveChangesAsync();

        TempData["Success"] = $"Borrowed {record.Quantity} x {equipment.ItemName}. " +
                              $"Available stock is now {equipment.AvailableStock}.";
        return RedirectToAction(nameof(Index));
    }

    // RETURN: mark as returned and restore stock
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Return(int id)
    {
        var record = await _context.BorrowRecords
            .Include(r => r.Equipment)
            .FirstOrDefaultAsync(r => r.Id == id);
        if (record == null) return NotFound();

        if (record.IsReturned)
        {
            TempData["Error"] = "This item was already returned.";
            return RedirectToAction(nameof(Index));
        }

        // Rule 2: restore the returned quantity to available stock
        record.IsReturned = true;
        record.Equipment!.AvailableStock += record.Quantity;
        await _context.SaveChangesAsync();

        TempData["Success"] = $"Returned {record.Quantity} x {record.Equipment.ItemName}. " +
                              $"Available stock is now {record.Equipment.AvailableStock}.";
        return RedirectToAction(nameof(Index));
    }

    // DELETE: removing an active record also restores its stock
    public async Task<IActionResult> Delete(int id)
    {
        var record = await _context.BorrowRecords
            .Include(r => r.Borrower)
            .Include(r => r.Equipment)
            .FirstOrDefaultAsync(r => r.Id == id);
        return record == null ? NotFound() : View(record);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var record = await _context.BorrowRecords
            .Include(r => r.Equipment)
            .FirstOrDefaultAsync(r => r.Id == id);
        if (record == null) return NotFound();

        if (!record.IsReturned && record.Equipment != null)
            record.Equipment.AvailableStock += record.Quantity;

        _context.BorrowRecords.Remove(record);
        await _context.SaveChangesAsync();
        TempData["Success"] = "Borrow record was deleted.";
        return RedirectToAction(nameof(Index));
    }

    private async Task LoadListsAsync(int? borrowerId = null, int? equipmentId = null)
    {
        ViewBag.BorrowerId = new SelectList(
            await _context.Borrowers.OrderBy(b => b.FullName)
                .Select(b => new { b.Id, Label = b.FullName + " (" + b.IdNumber + ")" })
                .ToListAsync(),
            "Id", "Label", borrowerId);

        ViewBag.EquipmentId = new SelectList(
            await _context.Equipments.OrderBy(e => e.AssetTag)
                .Select(e => new
                {
                    e.Id,
                    Label = e.AssetTag + " - " + e.ItemName + " (" + e.AvailableStock + " available"
                            + (e.IsOperational ? "" : ", under repair") + ")"
                })
                .ToListAsync(),
            "Id", "Label", equipmentId);
    }
}
