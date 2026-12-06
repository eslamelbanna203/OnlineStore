using System.Security.Claims;
using FinalProject.Data;
using FinalProject.Models;
using FinalProject.Services;
using FinalProject.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FinalProject.Controllers
{
    [Authorize]
    public class ReviewsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IPurchaseVerifier _purchaseVerifier;

        public ReviewsController(ApplicationDbContext context, IPurchaseVerifier purchaseVerifier)
        {
            _context = context;
            _purchaseVerifier = purchaseVerifier;
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Save(ReviewInputModel input)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId == null) return Challenge();

            if (!ModelState.IsValid)
            {
                TempData["ReviewError"] = "اختر تقييمًا من ١ إلى ٥ واكتب تعليقًا لا يتجاوز ١٠٠٠ حرف.";
                return BackToProduct(input.ProductId);
            }

            var product = await _context.Products
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == input.ProductId);

            if (product == null) return NotFound();

            if (product.SellerId == userId)
            {
                TempData["ReviewError"] = "لا يمكنك تقييم منتجك الخاص.";
                return BackToProduct(product.Id);
            }

            if (!await _purchaseVerifier.HasPurchasedAsync(userId, product.Id))
            {
                TempData["ReviewError"] = "يمكن للعملاء الذين اشتروا هذا المنتج فقط تقييمه.";
                return BackToProduct(product.Id);
            }

            var review = await _context.Reviews
                .FirstOrDefaultAsync(r => r.ProductId == product.Id && r.UserId == userId);

            if (review == null)
            {
                _context.Reviews.Add(new Review
                {
                    ProductId = product.Id,
                    UserId = userId,
                    Rating = input.Rating,
                    Comment = input.Comment.Trim()
                });
            }
            else
            {
                review.Rating = input.Rating;
                review.Comment = input.Comment.Trim();
                review.UpdatedAt = DateTime.UtcNow;
            }

            try
            {
                await _context.SaveChangesAsync();
                TempData["ReviewSuccess"] = "تم حفظ تقييمك.";
            }
            catch (DbUpdateException)
            {
                // e.g. two simultaneous submits hitting the unique (Product, User) index
                TempData["ReviewError"] = "تعذر حفظ تقييمك. يرجى المحاولة مرة أخرى.";
            }

            return BackToProduct(product.Id);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId == null) return Challenge();

            // Only matches a review that belongs to the current user
            var review = await _context.Reviews
                .FirstOrDefaultAsync(r => r.Id == id && r.UserId == userId);

            if (review == null) return NotFound();

            var productId = review.ProductId;
            _context.Reviews.Remove(review);
            await _context.SaveChangesAsync();

            TempData["ReviewSuccess"] = "تم حذف تقييمك.";
            return BackToProduct(productId);
        }

        private IActionResult BackToProduct(int productId)
        {
            return Redirect(Url.Action("Details", "Products", new { id = productId }) + "#reviews");
        }
    }
}
