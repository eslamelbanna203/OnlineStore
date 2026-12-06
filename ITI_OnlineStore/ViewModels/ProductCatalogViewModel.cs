using FinalProject.Models;

namespace FinalProject.ViewModels
{
    public class ProductCatalogViewModel
    {
        public IEnumerable<Product> Products { get; set; } = new List<Product>();
        public IEnumerable<Category> Categories { get; set; } = new List<Category>();

        public string? SearchQuery { get; set; }
        public int? SelectedCategoryId { get; set; }
        public string? SortOrder { get; set; }

        // productId -> rating summary (products with no reviews are absent)
        public Dictionary<int, RatingSummary> Ratings { get; set; } = new();

        public bool IsAuthenticated { get; set; }
        public HashSet<int> WishlistProductIds { get; set; } = new();
    }
}