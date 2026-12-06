using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FinalProject.Models
{
    public enum SellerRequestStatus
    {
        Pending = 0,
        Approved = 1,
        Rejected = 2
    }

    public class SellerRequest
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;

        [ForeignKey(nameof(UserId))]
        public ApplicationUser User { get; set; } = null!;

        [Required]
        public DateTime RequestDate { get; set; } = DateTime.UtcNow;

        [Required]
        public SellerRequestStatus Status { get; set; } = SellerRequestStatus.Pending;

        public DateTime? ReviewedDate { get; set; }

        // Nullable - only set once an admin reviews the request.
        public string? ReviewedByAdminId { get; set; }

        [ForeignKey(nameof(ReviewedByAdminId))]
        public ApplicationUser? ReviewedByAdmin { get; set; }
    }
}