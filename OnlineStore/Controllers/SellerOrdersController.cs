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
    [Authorize(Roles = "Seller")]
    public class SellerOrdersController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly OrderLifecycleService _lifecycle;

        public SellerOrdersController(ApplicationDbContext context, OrderLifecycleService lifecycle)
        {
            _context = context;
            _lifecycle = lifecycle;
        }

        private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        // GET: /SellerOrders  -> orders that contain MY products
        public async Task<IActionResult> Index()
        {
            var sellerId = CurrentUserId;

            var orders = await _context.Orders
                .Include(o => o.User)
                .Include(o => o.Items)
                .Where(o => o.Items.Any(i => i.SellerId == sellerId))
                .OrderByDescending(o => o.OrderDate)
                .ToListAsync();

            var rows = orders.Select(o =>
            {
                var mine = o.Items.Where(i => i.SellerId == sellerId).ToList();
                return new SellerOrderRowViewModel
                {
                    OrderId = o.Id,
                    OrderDate = o.OrderDate,
                    CustomerName = $"{o.User?.FirstName} {o.User?.LastName}".Trim(),
                    Status = o.Status,
                    MyItemsCount = mine.Sum(i => i.Quantity),
                    MyTotal = mine.Sum(i => i.LineTotal)
                };
            }).ToList();

            return View(rows);
        }

        // GET: /SellerOrders/Details/5
        public async Task<IActionResult> Details(int id)
        {
            var sellerId = CurrentUserId;

            var order = await _context.Orders
                .Include(o => o.User)
                .Include(o => o.Items)
                .FirstOrDefaultAsync(o => o.Id == id &&
                                          o.Items.Any(i => i.SellerId == sellerId));

            // Not found OR not containing this seller's products -> same answer.
            if (order == null) return NotFound();

            var model = new SellerOrderDetailsViewModel
            {
                Order = order,
                MyItems = order.Items.Where(i => i.SellerId == sellerId).ToList(),
                NextStatuses = OrderStatusRules.SellerNextStatuses(order.Status)
            };

            return View(model);
        }

        // POST: /SellerOrders/UpdateStatus
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatus(int id, OrderStatus newStatus)
        {
            var result = await _lifecycle.SellerChangeStatusAsync(id, CurrentUserId, newStatus);

            if (result.Success) TempData["Success"] = result.Message;
            else TempData["Error"] = result.Message;

            return RedirectToAction(nameof(Details), new { id });
        }
    }
}