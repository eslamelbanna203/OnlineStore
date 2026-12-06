using FinalProject.Data;
using FinalProject.Models;
using FinalProject.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FinalProject.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Administrator")]
    public class SellerRequestsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public SellerRequestsController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            var requests = await _context.SellerRequests
                .Include(r => r.User)
                .OrderByDescending(r => r.RequestDate)
                .Select(r => new AdminSellerRequestViewModel
                {
                    Id = r.Id,
                    UserId = r.UserId,
                    FullName = r.User.FirstName + " " + r.User.LastName,
                    Email = r.User.Email ?? string.Empty,
                    RequestDate = r.RequestDate,
                    Status = r.Status
                })
                .ToListAsync();

            return View(requests);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Approve(int id)
        {
            var request = await _context.SellerRequests
                .Include(r => r.User)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (request == null)
            {
                TempData["Error"] = "Seller request not found.";
                return RedirectToAction(nameof(Index));
            }

            if (request.Status != SellerRequestStatus.Pending)
            {
                TempData["Error"] = "Only pending requests can be approved.";
                return RedirectToAction(nameof(Index));
            }

            var adminId = _userManager.GetUserId(User);

            request.Status = SellerRequestStatus.Approved;
            request.ReviewedDate = DateTime.UtcNow;
            request.ReviewedByAdminId = adminId;

            if (!await _userManager.IsInRoleAsync(request.User, "Seller"))
            {
                await _userManager.AddToRoleAsync(request.User, "Seller");
            }

            await _context.SaveChangesAsync();

            TempData["Success"] = "Seller request approved.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reject(int id)
        {
            var request = await _context.SellerRequests
                .FirstOrDefaultAsync(r => r.Id == id);

            if (request == null)
            {
                TempData["Error"] = "Seller request not found.";
                return RedirectToAction(nameof(Index));
            }

            if (request.Status != SellerRequestStatus.Pending)
            {
                TempData["Error"] = "Only pending requests can be rejected.";
                return RedirectToAction(nameof(Index));
            }

            var adminId = _userManager.GetUserId(User);

            request.Status = SellerRequestStatus.Rejected;
            request.ReviewedDate = DateTime.UtcNow;
            request.ReviewedByAdminId = adminId;

            await _context.SaveChangesAsync();

            TempData["Success"] = "Seller request rejected.";
            return RedirectToAction(nameof(Index));
        }
    }
}