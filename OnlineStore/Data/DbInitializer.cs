using FinalProject.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace FinalProject.Data
{
    public static class DbInitializer
    {
        private static readonly string[] Roles = { "Customer", "Seller", "Administrator" };
        private const string DemoSellerId = "00000000-0000-0000-0000-000000000001";

        public static async Task SeedRolesAsync(IServiceProvider serviceProvider)
        {
            var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();
            foreach (var role in Roles)
            {
                if (!await roleManager.RoleExistsAsync(role))
                    await roleManager.CreateAsync(new IdentityRole(role));
            }
        }

        public static async Task SeedBootstrapAdminAsync(IServiceProvider serviceProvider, IConfiguration configuration)
        {
            var email = configuration["BootstrapAdmin:Email"];
            var password = configuration["BootstrapAdmin:Password"];
            if (string.IsNullOrWhiteSpace(email) && string.IsNullOrWhiteSpace(password))
                return;
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
                throw new InvalidOperationException("Set both BootstrapAdmin:Email and BootstrapAdmin:Password.");

            var userManager = serviceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var user = await userManager.FindByEmailAsync(email);
            if (user == null)
            {
                user = new ApplicationUser
                {
                    UserName = email,
                    Email = email,
                    EmailConfirmed = true,
                    FirstName = "Store",
                    LastName = "Administrator"
                };
                var createResult = await userManager.CreateAsync(user, password);
                if (!createResult.Succeeded)
                    throw new InvalidOperationException("Could not create the bootstrap administrator: " +
                        string.Join("; ", createResult.Errors.Select(error => error.Description)));
            }

            if (!await userManager.IsInRoleAsync(user, "Administrator"))
            {
                var roleResult = await userManager.AddToRoleAsync(user, "Administrator");
                if (!roleResult.Succeeded)
                    throw new InvalidOperationException("Could not assign the Administrator role: " +
                        string.Join("; ", roleResult.Errors.Select(error => error.Description)));
            }
        }

        public static async Task SeedDemoCatalogAsync(IServiceProvider serviceProvider)
        {
            var context = serviceProvider.GetRequiredService<ApplicationDbContext>();

            var seller = await context.Users.FindAsync(DemoSellerId);
            if (seller == null)
            {
                seller = new ApplicationUser
                {
                    Id = DemoSellerId,
                    UserName = "demo-catalog-seller@invalid.local",
                    NormalizedUserName = "DEMO-CATALOG-SELLER@INVALID.LOCAL",
                    Email = "demo-catalog-seller@invalid.local",
                    NormalizedEmail = "DEMO-CATALOG-SELLER@INVALID.LOCAL",
                    EmailConfirmed = false,
                    FirstName = "Demo",
                    LastName = "Catalog",
                    SecurityStamp = Guid.NewGuid().ToString(),
                    ConcurrencyStamp = Guid.NewGuid().ToString()
                };
                context.Users.Add(seller);
            }

            var categoryDefinitions = new[]
            {
                (Name: "Electronics", LegacyName: "إلكترونيات", Description: "Electronic devices and accessories"),
                (Name: "Home & Kitchen", LegacyName: "منزل ومطبخ", Description: "Useful products for your home"),
                (Name: "Sports", LegacyName: "رياضة", Description: "Sports and fitness equipment"),
                (Name: "Fashion", LegacyName: "أزياء", Description: "Clothing and everyday accessories"),
                (Name: "Computers", LegacyName: "", Description: "Laptops for work, study, and gaming"),
                (Name: "Audio", LegacyName: "", Description: "Headphones and audio gear"),
                (Name: "Beauty & Personal Care", LegacyName: "", Description: "Personal care products and accessories")
            };
            var categories = new Dictionary<string, Category>();
            foreach (var definition in categoryDefinitions)
            {
                var category = await context.Categories.FirstOrDefaultAsync(c =>
                    c.Name == definition.Name ||
                    (!string.IsNullOrEmpty(definition.LegacyName) && c.Name == definition.LegacyName));
                if (category == null)
                {
                    category = new Category { Name = definition.Name, Description = definition.Description };
                    context.Categories.Add(category);
                }
                category.Name = definition.Name;
                category.Description = definition.Description;
                categories[definition.Name] = category;
            }
            await context.SaveChangesAsync();

            var catalog = new[]
            {
                new { Name = "Black Wireless Headphones", Description = "Over-ear black headphones shown in the product photo.", Price = 1250m, Category = "Audio", Image = "OIP.webp" },
                new { Name = "HP Victus Gaming Laptop", Description = "HP Victus laptop shown in the product photo, suitable for gaming and demanding work.", Price = 28999m, Category = "Computers", Image = "OIP (1).webp" },
                new { Name = "Dell Laptop", Description = "Dell laptop shown in the product photo for everyday work and study.", Price = 15999m, Category = "Computers", Image = "s-l225.webp" },
                new { Name = "Amber Skincare Bottle Set", Description = "A set of amber cosmetic and skincare containers, as shown in the photo.", Price = 890m, Category = "Beauty & Personal Care", Image = "images.jpg" },
                new { Name = "Gold Accent Wireless Headphones", Description = "Over-ear headphones with gold accents, matching the product photo.", Price = 1749m, Category = "Audio", Image = "OIP (2).webp" },
                new { Name = "Amber Cosmetic Containers", Description = "Amber glass cosmetic containers displayed as a coordinated set.", Price = 540m, Category = "Beauty & Personal Care", Image = "2adc63c1-cd44-408e-9207-32f4fbef94ad.jpg" }
            };

            var existingProducts = await context.Products
                .Where(product => product.SellerId == seller.Id)
                .OrderBy(product => product.Id)
                .ToListAsync();

            for (var index = 0; index < catalog.Length; index++)
            {
                var item = catalog[index];
                Product product;
                if (index < existingProducts.Count)
                {
                    product = existingProducts[index];
                    if (product.Name == item.Name && product.ImagePath == item.Image)
                        continue;
                }
                else
                {
                    product = new Product { SellerId = seller.Id, AvailableQuantity = 10 };
                    context.Products.Add(product);
                }

                product.Name = item.Name;
                product.Description = item.Description;
                product.Price = item.Price;
                product.CategoryId = categories[item.Category].Id;
                product.ImagePath = item.Image;
            }

            await context.SaveChangesAsync();
        }
    }
}
