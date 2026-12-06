using FinalProject.Data;
using FinalProject.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FinalProject.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Administrator")]
    public class CategoriesController : Controller
    {
        private readonly ApplicationDbContext _context;

        public CategoriesController(ApplicationDbContext context)
        {
            _context = context;
        }

        // LIST
        public async Task<IActionResult> Index()
        {
            var categories = await _context.Categories
                .Include(c => c.Products)
                .OrderBy(c => c.Name)
                .ToListAsync();
            return View(categories);
        }

        // CREATE
        public IActionResult Create() => View();

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Name,Description")] Category category)
        {
            category.Name = category.Name?.Trim() ?? string.Empty;

            if (await _context.Categories.AnyAsync(c => c.Name == category.Name))
                ModelState.AddModelError(nameof(category.Name), "توجد فئة بهذا الاسم بالفعل.");

            if (!ModelState.IsValid) return View(category);

            _context.Categories.Add(category);
            await _context.SaveChangesAsync();

            TempData["Success"] = "تم إنشاء الفئة.";
            return RedirectToAction(nameof(Index));
        }

        // EDIT
        public async Task<IActionResult> Edit(int id)
        {
            var category = await _context.Categories.FindAsync(id);
            if (category == null) return NotFound();
            return View(category);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Name,Description")] Category input)
        {
            if (id != input.Id) return NotFound();

            var category = await _context.Categories.FindAsync(id);
            if (category == null) return NotFound();

            input.Name = input.Name?.Trim() ?? string.Empty;

            if (await _context.Categories.AnyAsync(c => c.Name == input.Name && c.Id != id))
                ModelState.AddModelError(nameof(input.Name), "توجد فئة بهذا الاسم بالفعل.");

            if (!ModelState.IsValid) return View(input);

            category.Name = input.Name;
            category.Description = input.Description;
            await _context.SaveChangesAsync();

            TempData["Success"] = "تم تحديث الفئة.";
            return RedirectToAction(nameof(Index));
        }

        // DELETE
        public async Task<IActionResult> Delete(int id)
        {
            var category = await _context.Categories
                .Include(c => c.Products)
                .FirstOrDefaultAsync(c => c.Id == id);
            if (category == null) return NotFound();
            return View(category);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var category = await _context.Categories
                .Include(c => c.Products)
                .FirstOrDefaultAsync(c => c.Id == id);
            if (category == null) return NotFound();

            if (category.Products.Any())
            {
                TempData["Error"] = "لا تزال هذه الفئة تحتوي على منتجات ولا يمكن حذفها. احذف المنتجات أو انقلها أولًا.";
                return RedirectToAction(nameof(Index));
            }

            _context.Categories.Remove(category);
            await _context.SaveChangesAsync();

            TempData["Success"] = "تم حذف الفئة.";
            return RedirectToAction(nameof(Index));
        }
    }
}
