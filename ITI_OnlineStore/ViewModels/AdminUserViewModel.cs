namespace FinalProject.ViewModels
{
    // One row in the Admin "Users" table. No password/hash data is ever included.
    public class AdminUserViewModel
    {
        public string Id { get; set; } = string.Empty;
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public bool IsSuspended { get; set; }
        public List<string> Roles { get; set; } = new();

        public string FullName => $"{FirstName} {LastName}".Trim();

        // The most important role is shown (a seller is also a customer).
        public string RoleDisplay =>
            Roles.Contains("Administrator") ? "Administrator" :
            Roles.Contains("Seller") ? "Seller" :
            Roles.Contains("Customer") ? "Customer" :
            (Roles.Count > 0 ? string.Join(", ", Roles) : "-");

        public bool IsAdministrator => Roles.Contains("Administrator");
    }
}