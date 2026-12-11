using InventoryMvcApp.Data;
using InventoryMvcApp.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace InventoryMvcApp.Controllers;

public class EquipmentsController : Controller
{
    private readonly InventoryDbContext _context;
    public EquipmentsController(InventoryDbContext context) => _context = context;

    // READ + SEARCH/FILTER: by ItemName/AssetTag and by Category
    public async Task<IActionResult> Index(string? searchString, int? categoryId)
    {
        var query = _context.Equipments
            .Include(e => e.Category)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(searchString))
        {
            var term = searchString.Trim().ToLower();
            query = query.Where(e => e.ItemName.ToLower().Contains(term)
                                  || e.AssetTag.ToLower().Contains(term));
        }

        if (categoryId.HasValue)
        {
            query = query.Where(e => e.CategoryId == categoryId.Value);
        }

        ViewBag.Categories = new SelectList(
            await _context.Categories.OrderBy(c => c.Name).ToListAsync(), "Id", "Name", categoryId);
        ViewBag.CurrentSearch = searchString;
        ViewBag.CurrentCategory = categoryId;

        return View(await query.OrderBy(e => e.AssetTag).ToListAsync());
    }

    // READ: single item with its borrowing history
    public async Task<IActionResult> Details(int id)
    {
        var equipment = await _context.Equipments
            .Include(e => e.Category)
            .Include(e => e.BorrowRecords)
                .ThenInclude(r => r.Borrower)
            .FirstOrDefaultAsync(e => e.Id == id);
        return equipment == null ? NotFound() : View(equipment);
    }

    // CREATE
    public async Task<IActionResult> Create()
    {
        await LoadCategoriesAsync();
        return View(new Equipment());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Equipment equipment)
    {
        if (await _context.Equipments.AnyAsync(e => e.AssetTag == equipment.AssetTag))
            ModelState.AddModelError(nameof(Equipment.AssetTag), "This asset tag is already in use.");

        if (!await _context.Categories.AnyAsync(c => c.Id == equipment.CategoryId))
            ModelState.AddModelError(nameof(Equipment.CategoryId), "Please select a category.");

        // New equipment starts with every unit available
        equipment.AvailableStock = equipment.TotalQuantity;
        ModelState.Remove(nameof(Equipment.AvailableStock));

        if (!ModelState.IsValid)
        {
            await LoadCategoriesAsync(equipment.CategoryId);
            return View(equipment);
        }

        _context.Equipments.Add(equipment);
        await _context.SaveChangesAsync();
        TempData["Success"] = $"{equipment.ItemName} ({equipment.AssetTag}) was added to the inventory.";
        return RedirectToAction(nameof(Index));
    }

    // UPDATE
    public async Task<IActionResult> Edit(int id)
    {
        var equipment = await _context.Equipments.FindAsync(id);
        if (equipment == null) return NotFound();
        await LoadCategoriesAsync(equipment.CategoryId);
        return View(equipment);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Equipment input)
    {
        if (id != input.Id) return BadRequest();

        var equipment = await _context.Equipments.FindAsync(id);
        if (equipment == null) return NotFound();

        if (await _context.Equipments.AnyAsync(e => e.AssetTag == input.AssetTag && e.Id != id))
            ModelState.AddModelError(nameof(Equipment.AssetTag), "This asset tag is already in use.");

        if (!await _context.Categories.AnyAsync(c => c.Id == input.CategoryId))
            ModelState.AddModelError(nameof(Equipment.CategoryId), "Please select a category.");

        // Units currently borrowed cannot disappear: keep them out on loan
        int borrowedOut = equipment.TotalQuantity - equipment.AvailableStock;
        if (input.TotalQuantity < borrowedOut)
            ModelState.AddModelError(nameof(Equipment.TotalQuantity),
                $"Total quantity cannot be less than the {borrowedOut} unit(s) currently borrowed.");

        ModelState.Remove(nameof(Equipment.AvailableStock));

        if (!ModelState.IsValid)
        {
            input.AvailableStock = equipment.AvailableStock;
            await LoadCategoriesAsync(input.CategoryId);
            return View(input);
        }

        equipment.AssetTag = input.AssetTag;
        equipment.ItemName = input.ItemName;
        equipment.Brand = input.Brand;
        equipment.CategoryId = input.CategoryId;
        equipment.UnitCost = input.UnitCost;
        equipment.TotalQuantity = input.TotalQuantity;
        equipment.AvailableStock = input.TotalQuantity - borrowedOut;
        equipment.DateAcquired = input.DateAcquired;
        equipment.IsOperational = input.IsOperational;

        await _context.SaveChangesAsync();
        TempData["Success"] = $"{equipment.ItemName} ({equipment.AssetTag}) was updated.";
        return RedirectToAction(nameof(Index));
    }

    // DELETE
    public async Task<IActionResult> Delete(int id)
    {
        var equipment = await _context.Equipments
            .Include(e => e.Category)
            .FirstOrDefaultAsync(e => e.Id == id);
        return equipment == null ? NotFound() : View(equipment);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var equipment = await _context.Equipments
            .Include(e => e.Category)
            .Include(e => e.BorrowRecords)
            .FirstOrDefaultAsync(e => e.Id == id);
        if (equipment == null) return NotFound();

        if (equipment.BorrowRecords.Any())
        {
            ModelState.AddModelError(string.Empty,
                "Cannot delete this equipment because it has borrowing records.");
            return View("Delete", equipment);
        }

        _context.Equipments.Remove(equipment);
        await _context.SaveChangesAsync();
        TempData["Success"] = $"{equipment.ItemName} ({equipment.AssetTag}) was deleted.";
        return RedirectToAction(nameof(Index));
    }

    private async Task LoadCategoriesAsync(int? selectedId = null)
    {
        ViewBag.CategoryId = new SelectList(
            await _context.Categories.OrderBy(c => c.Name).ToListAsync(), "Id", "Name", selectedId);
    }
}
