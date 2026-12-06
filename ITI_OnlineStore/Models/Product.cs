using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FinalProject.Models
{
    public class Product
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "اسم المنتج مطلوب.")]
        [StringLength(150, ErrorMessage = "يجب ألا يتجاوز اسم المنتج ١٥٠ حرفًا.")]
        [Display(Name = "اسم المنتج")]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "وصف المنتج مطلوب.")]
        [StringLength(2000, ErrorMessage = "يجب ألا يتجاوز وصف المنتج ٢٠٠٠ حرف.")]
        [Display(Name = "الوصف")]
        public string Description { get; set; } = string.Empty;

        [Column(TypeName = "decimal(18,2)")]
        [Range(typeof(decimal), "0.01", "1000000", ErrorMessage = "يجب أن يكون السعر أكبر من صفر.")]
        [Display(Name = "السعر")]
        public decimal Price { get; set; }

        [Display(Name = "الكمية المتاحة")]
        [Range(0, 100000, ErrorMessage = "يجب أن تكون الكمية بين ٠ و١٠٠٠٠٠.")]
        public int AvailableQuantity { get; set; }

        // Stores only the file name, e.g. "3f2a...c1.jpg".
        // The file lives in wwwroot/images/products/
        public string? ImagePath { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Category
        [Display(Name = "الفئة")]
        public int CategoryId { get; set; }
        public Category? Category { get; set; }

        // Seller (the existing Part 1 user)
        [Required]
        public string SellerId { get; set; } = string.Empty;
        public ApplicationUser? Seller { get; set; }
        public virtual ICollection<Review> Reviews { get; set; } = new List<Review>();
        public virtual ICollection<WishlistItem> WishlistItems { get; set; } = new List<WishlistItem>();
    }
}
