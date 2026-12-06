using FinalProject.Models;

namespace FinalProject.ViewModels
{
    // One row in the seller's order list.
    public class SellerOrderRowViewModel
    {
        public int OrderId { get; set; }
        public DateTime OrderDate { get; set; }
        public string CustomerName { get; set; } = string.Empty;
        public OrderStatus Status { get; set; }
        public int MyItemsCount { get; set; }
        public decimal MyTotal { get; set; }
    }

    // The seller's order details page.
    public class SellerOrderDetailsViewModel
    {
        public Order Order { get; set; } = null!;

        // Only the items that belong to THIS seller.
        public List<OrderItem> MyItems { get; set; } = new();
        public decimal MyTotal => MyItems.Sum(i => i.LineTotal);

        // Statuses the seller may move the order to right now.
        public List<OrderStatus> NextStatuses { get; set; } = new();
    }
}