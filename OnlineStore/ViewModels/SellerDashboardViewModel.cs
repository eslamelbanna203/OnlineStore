namespace FinalProject.ViewModels
{
    public class SellerDashboardViewModel
    {
        // Number of products owned by the logged-in seller.
        public int MyProducts { get; set; }

        // Number of DISTINCT orders that contain at least one of the seller's products.
        public int MyOrders { get; set; }

        // Sum of (UnitPrice * Quantity) of the seller's own order lines (cancelled orders excluded).
        public decimal MySales { get; set; }
    }
}