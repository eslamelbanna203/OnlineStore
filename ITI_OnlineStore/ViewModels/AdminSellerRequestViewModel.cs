using FinalProject.Models;

namespace FinalProject.ViewModels
{
    public class AdminSellerRequestViewModel
    {
        public int Id { get; set; }
        public string UserId { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public DateTime RequestDate { get; set; }
        public SellerRequestStatus Status { get; set; }
    }
}