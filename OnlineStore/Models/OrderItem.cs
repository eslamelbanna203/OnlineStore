using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FinalProject.Models
{
    public class OrderItem
    {
        public int Id { get; set; }

        public int OrderId { get; set; }
        public Order? Order { get; set; }

        // Nullable: if an admin deletes the product, the order history stays.
        public int? ProductId { get; set; }
        public Product? Product { get; set; }

        // Copy of the product's seller at purchase time (used for "orders containing my products").
        [Required]
        public string SellerId { get; set; } = string.Empty;

        // Copies taken at purchase time so history never changes.
        [Required]
        [StringLength(150)]
        public string ProductName { get; set; } = string.Empty;

        [Column(TypeName = "decimal(18,2)")]
        public decimal UnitPrice { get; set; }

        public int Quantity { get; set; }

        [NotMapped]
        public decimal LineTotal => UnitPrice * Quantity;
    }
}