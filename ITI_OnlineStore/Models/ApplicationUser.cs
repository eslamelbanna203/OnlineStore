// Gives us access to ASP.NET Core Identity classes
// such as IdentityUser.
using Microsoft.AspNetCore.Identity;

namespace FinalProject.Models
{
    // Custom user class for our application.
    // It inherits all the built-in Identity user properties
    // such as Id, Email, UserName, PasswordHash, etc.
    public class ApplicationUser : IdentityUser
    {
        // Stores the user's first name.
        public string FirstName { get; set; } = string.Empty;

        // Stores the user's last name.
        public string LastName { get; set; } = string.Empty;

        // True when an administrator has suspended this account.
        // Defaults to false so every existing user stays active after the migration.
        public bool IsSuspended { get; set; }

        // Navigation property representing the seller requests
        // made by this user.
        // This is a collection because one user can have seller requests.
        public ICollection<SellerRequest> SellerRequests { get; set; }
            = new List<SellerRequest>();
    }
}