using System.ComponentModel.DataAnnotations;

namespace FinalProject.ViewModels
{
    public class RatingSummary
    {
        public double Average { get; set; }
        public int Count { get; set; }
    }

    public class ReviewItemViewModel
    {
        public int Id { get; set; }
        public string UserId { get; set; } = string.Empty;
        public string ReviewerName { get; set; } = string.Empty;
        public int Rating { get; set; }
        public string Comment { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }

    public class ReviewInputModel
    {
        public int ProductId { get; set; }

        [Range(1, 5, ErrorMessage = "اختر تقييمًا من نجمة إلى خمس نجوم.")]
        public int Rating { get; set; }

        [Required(ErrorMessage = "اكتب تعليقك.")]
        [StringLength(1000, ErrorMessage = "يجب ألا يتجاوز التعليق ١٠٠٠ حرف.")]
        [Display(Name = "التعليق")]
        public string Comment { get; set; } = string.Empty;
    }
}
