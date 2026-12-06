using FinalProject.Data;
using FinalProject.Models;
using Microsoft.EntityFrameworkCore;

namespace FinalProject.Services
{
    public class OrderLifecycleService
    {
        private readonly ApplicationDbContext _context;

        public OrderLifecycleService(ApplicationDbContext context)
        {
            _context = context;
        }

        // Customer cancels HIS OWN order (only while Pending).
        public async Task<(bool Success, string Message)> CustomerCancelAsync(int orderId, string userId)
        {
            var order = await _context.Orders
                .Include(o => o.Items)
                .FirstOrDefaultAsync(o => o.Id == orderId && o.UserId == userId);

            if (order == null)
                return (false, "لم يتم العثور على الطلب.");

            if (!OrderStatusRules.CanCustomerCancel(order.Status))
                return (false, $"الطلب بحالة {order.Status.ToArabicLabel()} بالفعل ولا يمكن إلغاؤه الآن.");

            return await TransitionAsync(order, OrderStatus.Cancelled);
        }

        // Seller changes the status of an order that contains his products.
        public async Task<(bool Success, string Message)> SellerChangeStatusAsync(
            int orderId, string sellerId, OrderStatus newStatus)
        {
            var order = await _context.Orders
                .Include(o => o.Items)
                .FirstOrDefaultAsync(o => o.Id == orderId &&
                                          o.Items.Any(i => i.SellerId == sellerId));

            if (order == null)
                return (false, "لم يتم العثور على الطلب.");

            if (!OrderStatusRules.SellerNextStatuses(order.Status).Contains(newStatus))
                return (false, $"لا يمكن تغيير حالة الطلب من {order.Status.ToArabicLabel()} إلى {newStatus.ToArabicLabel()}.");

            return await TransitionAsync(order, newStatus);
        }

        // Changes the status safely. Cancelling also returns the stock.
        private async Task<(bool Success, string Message)> TransitionAsync(Order order, OrderStatus newStatus)
        {
            var oldStatus = order.Status;

            await using var transaction = await _context.Database.BeginTransactionAsync();

            // Only succeeds if the status is STILL what we read
            // (protects against double clicks / two people at once).
            int rows = await _context.Orders
                .Where(o => o.Id == order.Id && o.Status == oldStatus)
                .ExecuteUpdateAsync(s => s.SetProperty(o => o.Status, newStatus));

            if (rows == 0)
                return (false, "تم تعديل الطلب من مستخدم آخر. حدّث الصفحة ثم حاول مرة أخرى.");

            if (newStatus == OrderStatus.Cancelled)
            {
                foreach (var item in order.Items.Where(i => i.ProductId != null))
                {
                    int productId = item.ProductId!.Value;
                    int quantity = item.Quantity;

                    await _context.Products
                        .Where(p => p.Id == productId)
                        .ExecuteUpdateAsync(s => s.SetProperty(
                            p => p.AvailableQuantity,
                            p => p.AvailableQuantity + quantity));
                }
            }

            await transaction.CommitAsync();
            return (true, $"تم تغيير حالة الطلب رقم #{order.Id} إلى {newStatus.ToArabicLabel()}.");
        }
    }
}
