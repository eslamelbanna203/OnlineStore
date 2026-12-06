using FinalProject.Data;
using FinalProject.Models;
using FinalProject.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FinalProject.Controllers
{
    [Authorize]
    public class SellerController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public SellerController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: /Seller/Dashboard  -> statistics for the LOGGED-IN seller only
        [HttpGet]
        [Authorize(Roles = "Seller")]
        public async Task<IActionResult> Dashboard()
        {
            // The seller always comes from the authenticated user, never from the URL/form.
            var sellerId = _userManager.GetUserId(User)!;

            var model = new SellerDashboardViewModel
            {
                MyProducts = await _context.Products
                    .CountAsync(p => p.SellerId == sellerId),

                // Distinct orders containing at least one of my products.
                MyOrders = await _context.Orders
                    .CountAsync(o => o.Items.Any(i => i.SellerId == sellerId)),

                // Only MY order lines (UnitPrice * Quantity); cancelled orders are excluded.
                MySales = await _context.OrderItems
                    .Where(i => i.SellerId == sellerId && i.Order!.Status != OrderStatus.Cancelled)
                    .SumAsync(i => (decimal?)(i.UnitPrice * i.Quantity)) ?? 0m
            };

            return View(model);
        }

        [HttpGet]
        [ActionName("Request")]
        public async Task<IActionResult> RequestSellerRole()
        {
            var userId = _userManager.GetUserId(User);

            var isSeller = User.IsInRole("Seller");

            var pendingRequest = await _context.SellerRequests
                .AnyAsync(r => r.UserId == userId && r.Status == SellerRequestStatus.Pending);

            var lastRejected = await _context.SellerRequests
                .Where(r => r.UserId == userId)
                .OrderByDescending(r => r.RequestDate)
                .FirstOrDefaultAsync();

            var model = new SellerRequestViewModel
            {
                IsAlreadySeller = isSeller,
                HasPendingRequest = pendingRequest,
                WasRejected = lastRejected?.Status == SellerRequestStatus.Rejected
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [ActionName("Request")]
        public async Task<IActionResult> SubmitSellerRequest()
        {
            var userId = _userManager.GetUserId(User);

            if (User.IsInRole("Seller"))
            {
                TempData["Error"] = "You are already an approved seller.";
                return RedirectToAction(nameof(RequestSellerRole));
            }

            var hasPending = await _context.SellerRequests
                .AnyAsync(r => r.UserId == userId && r.Status == SellerRequestStatus.Pending);

            if (hasPending)
            {
                TempData["Error"] = "You already have a pending seller request.";
                return RedirectToAction(nameof(RequestSellerRole));
            }

            var sellerRequest = new SellerRequest
            {
                UserId = userId!,
                RequestDate = DateTime.UtcNow,
                Status = SellerRequestStatus.Pending
            };

            _context.SellerRequests.Add(sellerRequest);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Your seller request has been submitted.";
            return RedirectToAction(nameof(RequestSellerRole));
        }
    }
}
