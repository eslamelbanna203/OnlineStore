using System.Security.Claims;
using FinalProject.Data;
using FinalProject.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FinalProject.Controllers
{
    [Authorize]
    public class OrdersController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly OrderLifecycleService _lifecycle;

        public OrdersController(ApplicationDbContext context, OrderLifecycleService lifecycle)
        {
            _context = context;
            _lifecycle = lifecycle;
        }

        private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        // GET: /Orders  -> my order history
        public async Task<IActionResult> Index()
        {
            var userId = CurrentUserId;

            var orders = await _context.Orders
                .Include(o => o.Items)
                .Where(o => o.UserId == userId)
                .OrderByDescending(o => o.OrderDate)
                .ToListAsync();

            return View(orders);
        }

        // GET: /Orders/Details/5  -> one of MY orders
        public async Task<IActionResult> Details(int id)
        {
            var userId = CurrentUserId;

            var order = await _context.Orders
                .Include(o => o.Items)
                .FirstOrDefaultAsync(o => o.Id == id && o.UserId == userId);

            if (order == null) return NotFound();

            return View(order);
        }

        // POST: /Orders/Cancel/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id)
        {
            var result = await _lifecycle.CustomerCancelAsync(id, CurrentUserId);

            if (result.Success) TempData["Success"] = result.Message;
            else TempData["Error"] = result.Message;

            return RedirectToAction(nameof(Details), new { id });
        }
    }
}