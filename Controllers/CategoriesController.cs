using InventoryMvcApp.Data;
using InventoryMvcApp.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace InventoryMvcApp.Controllers;

public class CategoriesController : Controller
{
    private readonly InventoryDbContext _context;
    public CategoriesController(InventoryDbContext context) => _context = context;

    // READ: list categories with their equipment count
    public async Task<IActionResult> Index()
    {
        var categories = await _context.Categories
            .Include(c => c.Equipments)
            .OrderBy(c => c.Name)
            .ToListAsync();
        return View(categories);
    }

    // CREATE
    public IActionResult Create() => View();

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Category category)
    {
        if (await _context.Categories.AnyAsync(c => c.Name == category.Name))
            ModelState.AddModelError(nameof(Category.Name), "This category already exists.");

        if (!ModelState.IsValid) return View(category);

        _context.Categories.Add(category);
        await _context.SaveChangesAsync();
        TempData["Success"] = $"Category \"{category.Name}\" was added.";
        return RedirectToAction(nameof(Index));
    }

    // UPDATE
    public async Task<IActionResult> Edit(int id)
    {
        var category = await _context.Categories.FindAsync(id);
        return category == null ? NotFound() : View(category);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Category category)
    {
        if (id != category.Id) return BadRequest();

        if (await _context.Categories.AnyAsync(c => c.Name == category.Name && c.Id != id))
            ModelState.AddModelError(nameof(Category.Name), "This category already exists.");

        if (!ModelState.IsValid) return View(category);

        _context.Categories.Update(category);
        await _context.SaveChangesAsync();
        TempData["Success"] = $"Category \"{category.Name}\" was updated.";
        return RedirectToAction(nameof(Index));
    }

    // DELETE
    public async Task<IActionResult> Delete(int id)
    {
        var category = await _context.Categories
            .Include(c => c.Equipments)
            .FirstOrDefaultAsync(c => c.Id == id);
        return category == null ? NotFound() : View(category);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var category = await _context.Categories
            .Include(c => c.Equipments)
            .FirstOrDefaultAsync(c => c.Id == id);
        if (category == null) return NotFound();

        if (category.Equipments.Any())
        {
            ModelState.AddModelError(string.Empty,
                "Cannot delete this category because equipment is still assigned to it.");
            return View("Delete", category);
        }

        _context.Categories.Remove(category);
        await _context.SaveChangesAsync();
        TempData["Success"] = $"Category \"{category.Name}\" was deleted.";
        return RedirectToAction(nameof(Index));
    }
}
