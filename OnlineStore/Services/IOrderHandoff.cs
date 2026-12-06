namespace FinalProject.Services
{
    // One product line of the checkout (price is copied from the DB at checkout time).
    public class CheckoutLine
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public decimal UnitPrice { get; set; }
        public int Quantity { get; set; }
    }

    // Everything Student 5 needs to create an Order.
    public class CheckoutSummary
    {
        public string UserId { get; set; } = string.Empty;
        public string ShippingAddress { get; set; } = string.Empty;
        public string PhoneNumber { get; set; } = string.Empty;
        public List<CheckoutLine> Lines { get; set; } = new();
        public decimal Total => Lines.Sum(l => l.UnitPrice * l.Quantity);
    }

    // What Student 5's code returns to the cart.
    public class OrderHandoffResult
    {
        public bool Success { get; set; }
        public int? OrderId { get; set; }
        public string? ErrorMessage { get; set; }

        public static OrderHandoffResult Ok(int orderId) =>
            new() { Success = true, OrderId = orderId };

        public static OrderHandoffResult Fail(string message) =>
            new() { Success = false, ErrorMessage = message };
    }

    // Student 5 implements this interface in the Orders module.
    // It should create the Order + OrderItems, decrease Product.Quantity,
    // and do all of that inside ONE database transaction.
    public interface IOrderHandoff
    {
        Task<OrderHandoffResult> PlaceOrderAsync(CheckoutSummary summary);
    }
}