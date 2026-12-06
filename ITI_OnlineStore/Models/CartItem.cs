using System.ComponentModel.DataAnnotations;

namespace FinalProject.Models
{
    // One row = one product in one customer's cart.
    public class CartItem
    {
        public int Id { get; set; }

        // The customer who owns this cart row (ApplicationUser.Id is a string).
        [Required]
        public string UserId { get; set; } = string.Empty;
        public ApplicationUser? User { get; set; }

        // The product that was added.
        public int ProductId { get; set; }
        public Product? Product { get; set; }

        // How many units the customer wants. Must always be at least 1.
        [Range(1, int.MaxValue)]
        public int Quantity { get; set; }
    }
}