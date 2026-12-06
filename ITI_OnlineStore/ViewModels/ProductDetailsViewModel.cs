using FinalProject.Models;

namespace FinalProject.ViewModels
{
    public class ProductDetailsViewModel
    {
        public Product Product { get; set; } = null!;
        public string? SellerName { get; set; }

        public double AverageRating { get; set; }
        public int ReviewCount { get; set; }
        public List<ReviewItemViewModel> Reviews { get; set; } = new();

        public bool IsAuthenticated { get; set; }
        public string? CurrentUserId { get; set; }
        public bool IsInWishlist { get; set; }

        public bool CanReview { get; set; }
        public string? ReviewBlockedReason { get; set; }

        // Pre-filled with the user's existing review (Rating = 0 means none yet)
        public ReviewInputModel ReviewInput { get; set; } = new();
    }
}