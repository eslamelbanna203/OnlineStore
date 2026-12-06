using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace FinalProject.Models
{
    public class Category
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "اسم الفئة مطلوب.")]
        [StringLength(100, ErrorMessage = "يجب ألا يتجاوز اسم الفئة ١٠٠ حرف.")]
        [Display(Name = "اسم الفئة")]
        public string Name { get; set; } = string.Empty;

        [StringLength(500, ErrorMessage = "يجب ألا يتجاوز الوصف ٥٠٠ حرف.")]
        [Display(Name = "الوصف")]
        public string? Description { get; set; }

        [ValidateNever]
        public ICollection<Product> Products { get; set; } = new List<Product>();
    }
}
