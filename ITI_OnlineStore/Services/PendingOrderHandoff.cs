namespace FinalProject.Services
{
    // TEMPORARY implementation, so the project runs before Orders exists.
    // It creates nothing and the cart stays untouched.
    // Student 5 replaces this class (see Step 5).
    public class PendingOrderHandoff : IOrderHandoff
    {
        public Task<OrderHandoffResult> PlaceOrderAsync(CheckoutSummary summary)
        {
            return Task.FromResult(OrderHandoffResult.Fail(
                "The Orders module is not connected yet. Your cart has been kept."));
        }
    }
}