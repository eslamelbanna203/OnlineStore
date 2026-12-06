using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace FinalProject.ViewModels
{
    public class ProductViewModel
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

        [Required]
        [Range(typeof(decimal), "0.01", "1000000", ErrorMessage = "يجب أن يكون السعر أكبر من صفر.")]
        [Display(Name = "السعر")]
        public decimal Price { get; set; }

        [Display(Name = "الكمية المتاحة")]
        [Range(0, 100000, ErrorMessage = "يجب أن تكون الكمية بين ٠ و١٠٠٠٠٠.")]
        public int AvailableQuantity { get; set; }

        [Display(Name = "الفئة")]
        [Range(1, int.MaxValue, ErrorMessage = "يرجى اختيار فئة.")]
        public int CategoryId { get; set; }

        // Used on Edit to show / keep the current image
        public string? ExistingImagePath { get; set; }

        [Display(Name = "صورة المنتج")]
        public IFormFile? ImageFile { get; set; }

        [ValidateNever]
        public List<SelectListItem> Categories { get; set; } = new();
    }
}
