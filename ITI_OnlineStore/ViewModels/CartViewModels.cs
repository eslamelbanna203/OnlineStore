using System.ComponentModel.DataAnnotations;

namespace FinalProject.ViewModels
{
    // One line in the cart page / checkout summary.
    public class CartItemViewModel
    {
        public int CartItemId { get; set; }
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public string? ImageUrl { get; set; }
        public decimal UnitPrice { get; set; }
        public int Quantity { get; set; }

        // Current stock in the database (used to show warnings and block buttons).
        public int AvailableQuantity { get; set; }

        public decimal LineTotal => UnitPrice * Quantity;
        public bool ExceedsStock => Quantity > AvailableQuantity;
    }

    // The whole cart page.
    public class CartViewModel
    {
        public List<CartItemViewModel> Items { get; set; } = new();
        public decimal Total => Items.Sum(i => i.LineTotal);
        public bool HasStockIssues => Items.Any(i => i.ExceedsStock);
    }

    // The checkout page: cart summary + the information the customer must fill in.
    public class CheckoutViewModel
    {
        public List<CartItemViewModel> Items { get; set; } = new();
        public decimal Total => Items.Sum(i => i.LineTotal);

        [Required(ErrorMessage = "عنوان الشحن مطلوب.")]
        [StringLength(300, MinimumLength = 10)]
        [Display(Name = "عنوان الشحن")]
        public string ShippingAddress { get; set; } = string.Empty;

        [Required(ErrorMessage = "رقم الهاتف مطلوب.")]
        [Phone]
        [StringLength(20)]
        [Display(Name = "رقم الهاتف")]
        public string PhoneNumber { get; set; } = string.Empty;
    }
}
