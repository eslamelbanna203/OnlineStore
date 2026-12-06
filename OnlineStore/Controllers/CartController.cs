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
    // [Authorize] = only logged-in users can reach any action here.
    [Authorize]
    public class CartController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IOrderHandoff _orderHandoff;

        public CartController(ApplicationDbContext context, IOrderHandoff orderHandoff)
        {
            _context = context;
            _orderHandoff = orderHandoff;
        }

        // The Id of the logged-in user. Never taken from the URL or a form,
        // so a customer can only ever touch their own cart.
        private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        // Loads the current user's cart rows together with fresh product data from the DB.
        private async Task<List<CartItemViewModel>> LoadCartItemsAsync()
        {
            var userId = CurrentUserId;

            return await _context.CartItems
                .Where(c => c.UserId == userId)
                .Select(c => new CartItemViewModel
                {
                    CartItemId = c.Id,
                    ProductId = c.ProductId,
                    ProductName = c.Product!.Name,
                    ImageUrl = c.Product.ImagePath,         // ASSUMPTION: Product.ImageUrl
                    UnitPrice = c.Product.Price,
                    Quantity = c.Quantity,
                    AvailableQuantity = c.Product.AvailableQuantity  // ASSUMPTION: Product.Quantity = stock
                })
                .ToListAsync();
        }

        // ---------------------------------------------------------------
        // GET: /Cart  -> show the cart and the total price
        // ---------------------------------------------------------------
        public async Task<IActionResult> Index()
        {
            var model = new CartViewModel { Items = await LoadCartItemsAsync() };
            return View(model);
        }

        // ---------------------------------------------------------------
        // POST: /Cart/Add  -> add a product (or increase it if already in the cart)
        // ---------------------------------------------------------------
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Add(int productId, int quantity = 1)
        {
            // Where to go if something is wrong: back to the product page.
            var backToProduct = RedirectToAction("Details", "Products", new { id = productId });

            // Block zero / negative quantities.
            if (quantity <= 0)
            {
                TempData["Error"] = "Quantity must be at least 1.";
                return backToProduct;
            }

            var product = await _context.Products.FindAsync(productId);
            if (product == null) return NotFound();

            if (product.AvailableQuantity <= 0)
            {
                TempData["Error"] = $"Sorry, \"{product.Name}\" is out of stock.";
                return backToProduct;
            }

            var userId = CurrentUserId;
            var cartItem = await _context.CartItems
                .FirstOrDefaultAsync(c => c.UserId == userId && c.ProductId == productId);

            // 'long' avoids an overflow if someone sends a huge quantity.
            long newQuantity = (cartItem?.Quantity ?? 0) + (long)quantity;

            // Block adding more than the available stock.
            if (newQuantity > product.AvailableQuantity)
            {
                TempData["Error"] =
                    $"Only {product.AvailableQuantity} unit(s) of \"{product.Name}\" are available.";
                return backToProduct;
            }

            if (cartItem == null)
            {
                _context.CartItems.Add(new CartItem
                {
                    UserId = userId,
                    ProductId = productId,
                    Quantity = (int)newQuantity
                });
            }
            else
            {
                cartItem.Quantity = (int)newQuantity;
            }

            await _context.SaveChangesAsync();
            TempData["Success"] = $"\"{product.Name}\" was added to your cart.";
            return RedirectToAction(nameof(Index));
        }

        // ---------------------------------------------------------------
        // POST: /Cart/Increase  -> quantity + 1 (not above stock)
        // ---------------------------------------------------------------
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Increase(int cartItemId)
        {
            var userId = CurrentUserId;

            // Filtering by UserId means other customers' rows can never be found.
            var cartItem = await _context.CartItems
                .Include(c => c.Product)
                .FirstOrDefaultAsync(c => c.Id == cartItemId && c.UserId == userId);

            if (cartItem == null) return NotFound();

            if (cartItem.Quantity + 1 > cartItem.Product!.AvailableQuantity)
            {
                TempData["Error"] =
                    $"Only {cartItem.Product.AvailableQuantity} unit(s) of \"{cartItem.Product.Name}\" are available.";
                return RedirectToAction(nameof(Index));
            }

            cartItem.Quantity++;
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        // ---------------------------------------------------------------
        // POST: /Cart/Decrease  -> quantity - 1 (never below 1; use Remove to delete)
        // ---------------------------------------------------------------
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Decrease(int cartItemId)
        {
            var userId = CurrentUserId;
            var cartItem = await _context.CartItems
                .FirstOrDefaultAsync(c => c.Id == cartItemId && c.UserId == userId);

            if (cartItem == null) return NotFound();

            if (cartItem.Quantity <= 1)
            {
                TempData["Error"] = "Quantity cannot be less than 1. Use Remove to delete the item.";
                return RedirectToAction(nameof(Index));
            }

            cartItem.Quantity--;
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        // ---------------------------------------------------------------
        // POST: /Cart/Remove  -> delete one item from the cart
        // ---------------------------------------------------------------
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Remove(int cartItemId)
        {
            var userId = CurrentUserId;
            var cartItem = await _context.CartItems
                .FirstOrDefaultAsync(c => c.Id == cartItemId && c.UserId == userId);

            if (cartItem == null) return NotFound();

            _context.CartItems.Remove(cartItem);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Item removed from your cart.";
            return RedirectToAction(nameof(Index));
        }

        // ---------------------------------------------------------------
        // GET: /Cart/Checkout  -> show the order summary + address form
        // ---------------------------------------------------------------
        [HttpGet]
        public async Task<IActionResult> Checkout()
        {
            var items = await LoadCartItemsAsync();

            if (!items.Any())
            {
                TempData["Error"] = "Your cart is empty.";
                return RedirectToAction(nameof(Index));
            }

            // Stock check #1: stop early if the cart already has a problem.
            var problem = FindStockProblem(items);
            if (problem != null)
            {
                TempData["Error"] = problem;
                return RedirectToAction(nameof(Index));
            }

            return View(new CheckoutViewModel { Items = items });
        }

        // ---------------------------------------------------------------
        // POST: /Cart/Checkout  -> re-check stock and hand over to Orders
        // ---------------------------------------------------------------
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Checkout(CheckoutViewModel model)
        {
            // Always reload from the DB. Never trust prices or quantities from the form.
            var items = await LoadCartItemsAsync();
            model.Items = items;

            if (!items.Any())
            {
                TempData["Error"] = "Your cart is empty.";
                return RedirectToAction(nameof(Index));
            }

            // Stock check #2 (the important one): stock may have changed since adding to cart.
            var problem = FindStockProblem(items);
            if (problem != null)
            {
                TempData["Error"] = problem;
                return RedirectToAction(nameof(Index));
            }

            // Address / phone validation errors -> show the form again.
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // Build the data Student 5 needs. Prices come from the database.
            var summary = new CheckoutSummary
            {
                UserId = CurrentUserId,
                ShippingAddress = model.ShippingAddress,
                PhoneNumber = model.PhoneNumber,
                Lines = items.Select(i => new CheckoutLine
                {
                    ProductId = i.ProductId,
                    ProductName = i.ProductName,
                    UnitPrice = i.UnitPrice,
                    Quantity = i.Quantity
                }).ToList()
            };

            // Integration point: Student 5's code creates the order here.
            var result = await _orderHandoff.PlaceOrderAsync(summary);

            if (!result.Success)
            {
                ModelState.AddModelError(string.Empty,
                    result.ErrorMessage ?? "Could not place the order.");
                return View(model);
            }

            // The order was created and the cart was already cleared inside the same transaction.
            TempData["Success"] = $"Your order #{result.OrderId} was placed successfully!";
            return RedirectToAction("Details", "Orders", new { id = result.OrderId });
        }

        // Returns an error message if any item is invalid or above stock; otherwise null.
        private static string? FindStockProblem(List<CartItemViewModel> items)
        {
            foreach (var item in items)
            {
                if (item.Quantity <= 0)
                    return $"Invalid quantity for \"{item.ProductName}\".";

                if (item.AvailableQuantity <= 0)
                    return $"\"{item.ProductName}\" is out of stock. Please remove it from your cart.";

                if (item.Quantity > item.AvailableQuantity)
                    return $"Only {item.AvailableQuantity} unit(s) of \"{item.ProductName}\" are available. Please reduce the quantity.";
            }
            return null;
        }
    }
}