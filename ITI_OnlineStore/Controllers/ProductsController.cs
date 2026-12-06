using System.Security.Claims;
using FinalProject.Data;
using FinalProject.Models;
using FinalProject.Services;
using FinalProject.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FinalProject.Controllers
{
    public class ProductsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IPurchaseVerifier _purchaseVerifier;

        public ProductsController(ApplicationDbContext context, IPurchaseVerifier purchaseVerifier)
        {
            _context = context;
            _purchaseVerifier = purchaseVerifier;
        }

        public async Task<IActionResult> Index(string? searchQuery, int? categoryId, string? sortOrder)
        {
            var productsQuery = _context.Products
                .AsNoTracking()
                .Include(p => p.Category)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(searchQuery))
            {
                productsQuery = productsQuery.Where(p =>
                    p.Name.Contains(searchQuery) ||
                    (p.Description != null && p.Description.Contains(searchQuery)));
            }

            if (categoryId.HasValue && categoryId.Value > 0)
            {
                productsQuery = productsQuery.Where(p => p.CategoryId == categoryId.Value);
            }

            productsQuery = sortOrder switch
            {
                "price_asc" => productsQuery.OrderBy(p => p.Price),
                "price_desc" => productsQuery.OrderByDescending(p => p.Price),
                _ => productsQuery.OrderByDescending(p => p.Id)
            };

            var products = await productsQuery.ToListAsync();
            var productIds = products.Select(p => p.Id).ToList();

            var ratings = await _context.Reviews
                .Where(r => productIds.Contains(r.ProductId))
                .GroupBy(r => r.ProductId)
                .Select(g => new
                {
                    ProductId = g.Key,
                    Average = g.Average(r => (double)r.Rating),
                    Count = g.Count()
                })
                .ToDictionaryAsync(
                    x => x.ProductId,
                    x => new RatingSummary { Average = x.Average, Count = x.Count });

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var wishlistIds = new HashSet<int>();
            if (userId != null)
            {
                var ids = await _context.WishlistItems
                    .Where(w => w.UserId == userId && productIds.Contains(w.ProductId))
                    .Select(w => w.ProductId)
                    .ToListAsync();
                wishlistIds = ids.ToHashSet();
            }

            var viewModel = new ProductCatalogViewModel
            {
                Products = products,
                Categories = await _context.Categories.AsNoTracking().OrderBy(c => c.Name).ToListAsync(),
                SearchQuery = searchQuery,
                SelectedCategoryId = categoryId,
                SortOrder = sortOrder,
                Ratings = ratings,
                IsAuthenticated = userId != null,
                WishlistProductIds = wishlistIds
            };

            return View(viewModel);
        }

        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var product = await _context.Products
                .AsNoTracking()
                .Include(p => p.Category)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (product == null)
            {
                return NotFound();
            }

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var reviews = await _context.Reviews
                .AsNoTracking()
                .Where(r => r.ProductId == product.Id)
                .OrderByDescending(r => r.CreatedAt)
                .Select(r => new ReviewItemViewModel
                {
                    Id = r.Id,
                    UserId = r.UserId,
                    ReviewerName = r.User!.FirstName,
                    Rating = r.Rating,
                    Comment = r.Comment,
                    CreatedAt = r.CreatedAt,
                    UpdatedAt = r.UpdatedAt
                })
                .ToListAsync();

            string? sellerName = null;
            if (!string.IsNullOrEmpty(product.SellerId))
            {
                sellerName = await _context.Users
                    .Where(u => u.Id == product.SellerId)
                    .Select(u => u.FirstName + " " + u.LastName)
                    .FirstOrDefaultAsync();
            }

            var vm = new ProductDetailsViewModel
            {
                Product = product,
                SellerName = sellerName,
                Reviews = reviews,
                ReviewCount = reviews.Count,
                AverageRating = reviews.Count == 0 ? 0 : reviews.Average(r => r.Rating),
                IsAuthenticated = userId != null,
                CurrentUserId = userId
            };

            if (userId != null)
            {
                vm.IsInWishlist = await _context.WishlistItems
                    .AnyAsync(w => w.UserId == userId && w.ProductId == product.Id);

                var myReview = reviews.FirstOrDefault(r => r.UserId == userId);
                if (myReview != null)
                {
                    vm.ReviewInput = new ReviewInputModel
                    {
                        ProductId = product.Id,
                        Rating = myReview.Rating,
                        Comment = myReview.Comment
                    };
                }

                if (product.SellerId == userId)
                {
                    vm.ReviewBlockedReason = "You can't review your own product.";
                }
                else if (!await _purchaseVerifier.HasPurchasedAsync(userId, product.Id))
                {
                    vm.ReviewBlockedReason = "Only customers who purchased this product can review it.";
                }
                else
                {
                    vm.CanReview = true;
                }
            }

            return View(vm);
        }
    }
}