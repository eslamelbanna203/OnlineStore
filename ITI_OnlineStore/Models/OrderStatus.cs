namespace FinalProject.Models
{
    public enum OrderStatus
    {
        Pending = 0,
        Confirmed = 1,
        Shipped = 2,
        Delivered = 3,
        Cancelled = 4
    }

    // All lifecycle rules in ONE place.
    public static class OrderStatusRules
    {
        // A customer may cancel only while the order is still Pending.
        public static bool CanCustomerCancel(OrderStatus status)
            => status == OrderStatus.Pending;

        // The statuses a seller may move an order to, from the current status.
        public static List<OrderStatus> SellerNextStatuses(OrderStatus current)
        {
            return current switch
            {
                OrderStatus.Pending => new List<OrderStatus> { OrderStatus.Confirmed, OrderStatus.Cancelled },
                OrderStatus.Confirmed => new List<OrderStatus> { OrderStatus.Shipped, OrderStatus.Cancelled },
                OrderStatus.Shipped => new List<OrderStatus> { OrderStatus.Delivered },
                _ => new List<OrderStatus>() // Delivered / Cancelled are final
            };
        }
    }
}