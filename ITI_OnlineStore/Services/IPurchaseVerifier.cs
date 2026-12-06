namespace FinalProject.Services
{
    public interface IPurchaseVerifier
    {
        Task<bool> HasPurchasedAsync(string userId, int productId);
    }

    /// <summary>
    /// TEMPORARY: the Orders system does not exist yet, so this allows every
    /// logged-in user to review. Replace it once Orders are implemented.
    /// </summary>
    public class NoOrdersPurchaseVerifier : IPurchaseVerifier
    {
        public Task<bool> HasPurchasedAsync(string userId, int productId) => Task.FromResult(true);
    }

    // FUTURE (illustrative only, entity names depend on whoever builds Orders):
    //
    // public class OrderPurchaseVerifier : IPurchaseVerifier
    // {
    //     private readonly ApplicationDbContext _context;
    //     public OrderPurchaseVerifier(ApplicationDbContext context) => _context = context;
    //
    //     public Task<bool> HasPurchasedAsync(string userId, int productId) =>
    //         _context.OrderItems.AnyAsync(i => i.ProductId == productId
    //             && i.Order.UserId == userId
    //             && i.Order.Status == OrderStatus.Delivered);
    // }
    //
    // Agree with your team whether "purchased" means Delivered or any non-cancelled order.
}