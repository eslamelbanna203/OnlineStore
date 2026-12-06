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
    public class UsersController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public UsersController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: /Admin/Users
        public async Task<IActionResult> Index()
        {
            var users = await _context.Users
                .AsNoTracking()
                .OrderBy(u => u.Email)
                .Select(u => new AdminUserViewModel
                {
                    Id = u.Id,
                    FirstName = u.FirstName,
                    LastName = u.LastName,
                    Email = u.Email ?? string.Empty,
                    IsSuspended = u.IsSuspended,
                    Roles = (from ur in _context.UserRoles
                             join r in _context.Roles on ur.RoleId equals r.Id
                             where ur.UserId == u.Id
                             select r.Name ?? string.Empty).ToList()
                })
                .ToListAsync();

            ViewBag.CurrentUserId = _userManager.GetUserId(User);
            return View(users);
        }

        // POST: /Admin/Users/Suspend/{id}
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Suspend(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null)
            {
                TempData["Error"] = "User not found.";
                return RedirectToAction(nameof(Index));
            }

            if (user.Id == _userManager.GetUserId(User))
            {
                TempData["Error"] = "You cannot suspend your own account.";
                return RedirectToAction(nameof(Index));
            }

            if (await _userManager.IsInRoleAsync(user, "Administrator"))
            {
                TempData["Error"] = "Administrator accounts cannot be suspended.";
                return RedirectToAction(nameof(Index));
            }

            if (user.IsSuspended)
            {
                TempData["Error"] = "This user is already suspended.";
                return RedirectToAction(nameof(Index));
            }

            user.IsSuspended = true;
            var result = await _userManager.UpdateAsync(user);
            if (!result.Succeeded)
            {
                TempData["Error"] = "Could not suspend the user.";
                return RedirectToAction(nameof(Index));
            }

            // Invalidates the user's existing login cookie so they are signed out on their next request.
            await _userManager.UpdateSecurityStampAsync(user);

            TempData["Success"] = $"{user.Email} has been suspended.";
            return RedirectToAction(nameof(Index));
        }

        // POST: /Admin/Users/Activate/{id}
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Activate(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null)
            {
                TempData["Error"] = "User not found.";
                return RedirectToAction(nameof(Index));
            }

            if (!user.IsSuspended)
            {
                TempData["Error"] = "This user is already active.";
                return RedirectToAction(nameof(Index));
            }

            user.IsSuspended = false;
            var result = await _userManager.UpdateAsync(user);

            if (result.Succeeded)
                TempData["Success"] = $"{user.Email} has been activated.";
            else
                TempData["Error"] = "Could not activate the user.";

            return RedirectToAction(nameof(Index));
        }
    }
}