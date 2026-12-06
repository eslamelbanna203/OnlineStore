using FinalProject.Data;
using FinalProject.Models;
using Microsoft.EntityFrameworkCore;

namespace FinalProject.Services
{
    public class OrderHandoff : IOrderHandoff
    {
        private readonly ApplicationDbContext _context;

        public OrderHandoff(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<OrderHandoffResult> PlaceOrderAsync(CheckoutSummary summary)
        {
            if (summary.Lines.Count == 0)
                return OrderHandoffResult.Fail("Your cart is empty.");

            // If we return before CommitAsync, the transaction is rolled back automatically.
            await using var transaction = await _context.Database.BeginTransactionAsync();

            try
            {
                var productIds = summary.Lines.Select(l => l.ProductId).ToList();

                // Fresh product data (price + seller) straight from the database.
                var products = await _context.Products
                    .AsNoTracking()
                    .Where(p => productIds.Contains(p.Id))
                    .ToDictionaryAsync(p => p.Id);

                var order = new Order
                {
                    UserId = summary.UserId,
                    ShippingAddress = summary.ShippingAddress,
                    PhoneNumber = summary.PhoneNumber,
                    Status = OrderStatus.Pending,
                    OrderDate = DateTime.UtcNow
                };

                foreach (var line in summary.Lines)
                {
                    if (line.Quantity <= 0 || !products.TryGetValue(line.ProductId, out var product))
                    {
                        return OrderHandoffResult.Fail(
                            $"\"{line.ProductName}\" is no longer available.");
                    }

                    // Atomic stock decrease: it only succeeds if enough stock is still there.
                    int quantity = line.Quantity;
                    int rows = await _context.Products
                        .Where(p => p.Id == line.ProductId && p.AvailableQuantity >= quantity)
                        .ExecuteUpdateAsync(s => s.SetProperty(
                            p => p.AvailableQuantity,
                            p => p.AvailableQuantity - quantity));

                    if (rows == 0)
                    {
                        return OrderHandoffResult.Fail(
                            $"Not enough stock for \"{product.Name}\". Please update your cart.");
                    }

                    order.Items.Add(new OrderItem
                    {
                        ProductId = product.Id,
                        SellerId = product.SellerId,
                        ProductName = product.Name,
                        UnitPrice = product.Price,   // price from the DB, never from the form
                        Quantity = quantity
                    });
                }

                order.TotalAmount = order.Items.Sum(i => i.UnitPrice * i.Quantity);

                _context.Orders.Add(order);
                await _context.SaveChangesAsync();

                // Empty the customer's cart inside the same transaction.
                await _context.CartItems
                    .Where(c => c.UserId == summary.UserId)
                    .ExecuteDeleteAsync();

                await transaction.CommitAsync();
                return OrderHandoffResult.Ok(order.Id);
            }
            catch (Exception)
            {
                return OrderHandoffResult.Fail(
                    "Something went wrong while placing your order. Your cart has been kept.");
            }
        }
    }
}