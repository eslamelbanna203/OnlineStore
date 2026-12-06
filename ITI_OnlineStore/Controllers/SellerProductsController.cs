using FinalProject.Data;
using FinalProject.Models;
using FinalProject.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace FinalProject.Controllers
{
    [Authorize] // must be logged in; approved-seller check is done in every action
    public class SellerProductsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IWebHostEnvironment _env;

        private static readonly string[] AllowedExtensions = { ".jpg", ".jpeg", ".png", ".gif", ".webp" };
        private const long MaxImageBytes = 2 * 1024 * 1024; // 2 MB

        public SellerProductsController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            IWebHostEnvironment env)
        {
            _context = context;
            _userManager = userManager;
            _env = env;
        }

        // ---------- SECURITY HELPERS ----------

        // Returns the logged-in user ONLY if they are an approved seller
        // (Part 1 adds the "Seller" role when the admin approves the request).
        // Checked against the DATABASE, not just the cookie.
        private async Task<ApplicationUser?> GetApprovedSellerAsync()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return null;

            return await _userManager.IsInRoleAsync(user, "Seller") ? user : null;
        }

        private IActionResult NotApprovedResult()
        {
            TempData["Error"] = "Only approved sellers can manage products. Please submit a seller request.";
            return RedirectToAction("Request", "Seller");
        }

        // ---------- LIST ----------

        public async Task<IActionResult> Index()
        {
            var seller = await GetApprovedSellerAsync();
            if (seller == null) return NotApprovedResult();

            var products = await _context.Products
                .Include(p => p.Category)
                .Where(p => p.SellerId == seller.Id)          // ONLY my products
                .OrderByDescending(p => p.CreatedAt)
                .ToListAsync();

            return View(products);
        }

        // ---------- CREATE ----------

        public async Task<IActionResult> Create()
        {
            var seller = await GetApprovedSellerAsync();
            if (seller == null) return NotApprovedResult();

            var vm = new ProductViewModel { Categories = await GetCategoryItemsAsync() };
            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ProductViewModel vm)
        {
            var seller = await GetApprovedSellerAsync();
            if (seller == null) return NotApprovedResult();

            if (!await _context.Categories.AnyAsync(c => c.Id == vm.CategoryId))
                ModelState.AddModelError(nameof(vm.CategoryId), "Selected category does not exist.");

            if (vm.ImageFile == null)
                ModelState.AddModelError(nameof(vm.ImageFile), "Please upload a product image.");
            else
            {
                var error = ValidateImage(vm.ImageFile);
                if (error != null) ModelState.AddModelError(nameof(vm.ImageFile), error);
            }

            if (!ModelState.IsValid)
            {
                vm.Categories = await GetCategoryItemsAsync();
                return View(vm);
            }

            var product = new Product
            {
                Name = vm.Name.Trim(),
                Description = vm.Description.Trim(),
                Price = vm.Price,
                AvailableQuantity = vm.AvailableQuantity,
                CategoryId = vm.CategoryId,
                SellerId = seller.Id,                          // set on the SERVER, never from the form
                ImagePath = await SaveImageAsync(vm.ImageFile!),
                CreatedAt = DateTime.UtcNow
            };

            _context.Products.Add(product);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Product added successfully.";
            return RedirectToAction(nameof(Index));
        }

        // ---------- EDIT ----------

        public async Task<IActionResult> Edit(int id)
        {
            var seller = await GetApprovedSellerAsync();
            if (seller == null) return NotApprovedResult();

            // OWNERSHIP CHECK: product must belong to the current seller
            var product = await _context.Products
                .FirstOrDefaultAsync(p => p.Id == id && p.SellerId == seller.Id);
            if (product == null) return NotFound();

            var vm = new ProductViewModel
            {
                Id = product.Id,
                Name = product.Name,
                Description = product.Description,
                Price = product.Price,
                AvailableQuantity = product.AvailableQuantity,
                CategoryId = product.CategoryId,
                ExistingImagePath = product.ImagePath,
                Categories = await GetCategoryItemsAsync()
            };
            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, ProductViewModel vm)
        {
            var seller = await GetApprovedSellerAsync();
            if (seller == null) return NotApprovedResult();

            if (id != vm.Id) return NotFound();

            // OWNERSHIP CHECK (again, on POST - never trust the GET)
            var product = await _context.Products
                .FirstOrDefaultAsync(p => p.Id == id && p.SellerId == seller.Id);
            if (product == null) return NotFound();

            if (!await _context.Categories.AnyAsync(c => c.Id == vm.CategoryId))
                ModelState.AddModelError(nameof(vm.CategoryId), "Selected category does not exist.");

            if (vm.ImageFile != null)
            {
                var error = ValidateImage(vm.ImageFile);
                if (error != null) ModelState.AddModelError(nameof(vm.ImageFile), error);
            }

            if (!ModelState.IsValid)
            {
                vm.ExistingImagePath = product.ImagePath;
                vm.Categories = await GetCategoryItemsAsync();
                return View(vm);
            }

            product.Name = vm.Name.Trim();
            product.Description = vm.Description.Trim();
            product.Price = vm.Price;
            product.AvailableQuantity = vm.AvailableQuantity;
            product.CategoryId = vm.CategoryId;

            if (vm.ImageFile != null)
            {
                var oldImage = product.ImagePath;
                product.ImagePath = await SaveImageAsync(vm.ImageFile);
                DeleteImage(oldImage);
            }

            await _context.SaveChangesAsync();

            TempData["Success"] = "Product updated successfully.";
            return RedirectToAction(nameof(Index));
        }

        // ---------- UPDATE QUANTITY ----------

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateQuantity(int id, int quantity)
        {
            var seller = await GetApprovedSellerAsync();
            if (seller == null) return NotApprovedResult();

            // OWNERSHIP CHECK
            var product = await _context.Products
                .FirstOrDefaultAsync(p => p.Id == id && p.SellerId == seller.Id);
            if (product == null) return NotFound();

            if (quantity < 0 || quantity > 100000)
            {
                TempData["Error"] = "Quantity must be between 0 and 100000.";
                return RedirectToAction(nameof(Index));
            }

            product.AvailableQuantity = quantity;
            await _context.SaveChangesAsync();

            TempData["Success"] = $"Quantity of \"{product.Name}\" updated to {quantity}.";
            return RedirectToAction(nameof(Index));
        }

        // ---------- DELETE ----------

        public async Task<IActionResult> Delete(int id)
        {
            var seller = await GetApprovedSellerAsync();
            if (seller == null) return NotApprovedResult();

            // OWNERSHIP CHECK
            var product = await _context.Products
                .Include(p => p.Category)
                .FirstOrDefaultAsync(p => p.Id == id && p.SellerId == seller.Id);
            if (product == null) return NotFound();

            return View(product);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var seller = await GetApprovedSellerAsync();
            if (seller == null) return NotApprovedResult();

            // OWNERSHIP CHECK
            var product = await _context.Products
                .FirstOrDefaultAsync(p => p.Id == id && p.SellerId == seller.Id);
            if (product == null) return NotFound();

            DeleteImage(product.ImagePath);
            _context.Products.Remove(product);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Product deleted.";
            return RedirectToAction(nameof(Index));
        }

        // ---------- PRIVATE HELPERS ----------

        private async Task<List<SelectListItem>> GetCategoryItemsAsync()
        {
            return await _context.Categories
                .OrderBy(c => c.Name)
                .Select(c => new SelectListItem { Value = c.Id.ToString(), Text = c.Name })
                .ToListAsync();
        }

        private static string? ValidateImage(IFormFile file)
        {
            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!AllowedExtensions.Contains(ext))
                return "Only JPG, PNG, GIF or WEBP images are allowed.";
            if (file.Length == 0 || file.Length > MaxImageBytes)
                return "Image must not be empty and must be 2 MB or smaller.";
            return null;
        }

        private async Task<string> SaveImageAsync(IFormFile file)
        {
            var folder = Path.Combine(_env.WebRootPath, "images", "products");
            Directory.CreateDirectory(folder);

            var fileName = $"{Guid.NewGuid()}{Path.GetExtension(file.FileName).ToLowerInvariant()}";
            var fullPath = Path.Combine(folder, fileName);

            using var stream = new FileStream(fullPath, FileMode.Create);
            await file.CopyToAsync(stream);
            return fileName;
        }

        private void DeleteImage(string? fileName)
        {
            if (string.IsNullOrEmpty(fileName)) return;

            var fullPath = Path.Combine(_env.WebRootPath, "images", "products", Path.GetFileName(fileName));
            if (System.IO.File.Exists(fullPath))
                System.IO.File.Delete(fullPath);
        }
    }
}