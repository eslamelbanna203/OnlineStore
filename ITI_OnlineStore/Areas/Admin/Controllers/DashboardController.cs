using FinalProject.Data;
using FinalProject.Models;
using FinalProject.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FinalProject.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Administrator")]
    public class DashboardController : Controller
    {
        private readonly ApplicationDbContext _context;

        public DashboardController(ApplicationDbContext context)
        {
            _context = context;
        }

        // IDs of all users that have the given role.
        private IQueryable<string> UserIdsInRole(string roleName) =>
            from ur in _context.UserRoles
            join r in _context.Roles on ur.RoleId equals r.Id
            where r.Name == roleName
            select ur.UserId;

        // GET: /Admin/Dashboard
        public async Task<IActionResult> Index()
        {
            var sellerIds = UserIdsInRole("Seller");
            var adminIds = UserIdsInRole("Administrator");

            var model = new AdminDashboardViewModel
            {
                // Approved sellers keep the "Customer" role too, so they are excluded here
                // to avoid counting the same person as both a customer and a seller.
                TotalCustomers = await UserIdsInRole("Customer")
                    .Where(id => !sellerIds.Contains(id) && !adminIds.Contains(id))
                    .CountAsync(),
                TotalSellers = await sellerIds.CountAsync(),
                TotalProducts = await _context.Products.CountAsync(),
                TotalOrders = await _context.Orders.CountAsync(),
                PendingOrders = await _context.Orders.CountAsync(o => o.Status == OrderStatus.Pending)
            };

            return View(model);
        }
    }
}