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
                (Name: "إلكترونيات", LegacyName: "Electronics", Description: "أجهزة إلكترونية وملحقاتها"),
                (Name: "المنزل والمطبخ", LegacyName: "Home & Kitchen", Description: "منتجات مفيدة لمنزلك"),
                (Name: "الرياضة", LegacyName: "Sports", Description: "معدات الرياضة واللياقة البدنية"),
                (Name: "الأزياء", LegacyName: "Fashion", Description: "ملابس وإكسسوارات يومية"),
                (Name: "أجهزة الكمبيوتر", LegacyName: "Computers", Description: "أجهزة كمبيوتر محمولة للعمل والدراسة والألعاب"),
                (Name: "الصوتيات", LegacyName: "Audio", Description: "سماعات وأجهزة صوتية"),
                (Name: "الجمال والعناية الشخصية", LegacyName: "Beauty & Personal Care", Description: "منتجات العناية الشخصية وإكسسواراتها")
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
                if (!string.IsNullOrWhiteSpace(definition.LegacyName))
                    categories[definition.LegacyName] = category;
            }
            await context.SaveChangesAsync();

            var catalog = new[]
            {
                new { Name = "سماعات رأس لاسلكية سوداء", Description = "سماعات رأس سوداء تغطي الأذن كما تظهر في صورة المنتج.", Price = 1250m, Category = "Audio", Image = "OIP.webp" },
                new { Name = "لابتوب HP Victus للألعاب", Description = "لابتوب HP Victus مناسب للألعاب والأعمال التي تتطلب أداءً عاليًا.", Price = 28999m, Category = "Computers", Image = "OIP (1).webp" },
                new { Name = "لابتوب Dell", Description = "لابتوب Dell للاستخدام اليومي والعمل والدراسة.", Price = 15999m, Category = "Computers", Image = "s-l225.webp" },
                new { Name = "مجموعة عبوات للعناية بالبشرة", Description = "مجموعة من العبوات الزجاجية بلون كهرماني لمستحضرات التجميل والعناية بالبشرة.", Price = 890m, Category = "Beauty & Personal Care", Image = "images.jpg" },
                new { Name = "سماعات رأس لاسلكية بلمسات ذهبية", Description = "سماعات رأس تغطي الأذن بلمسات ذهبية كما تظهر في صورة المنتج.", Price = 1749m, Category = "Audio", Image = "OIP (2).webp" },
                new { Name = "عبوات مستحضرات تجميل كهرمانية", Description = "مجموعة متناسقة من العبوات الزجاجية الكهرمانية لمستحضرات التجميل.", Price = 540m, Category = "Beauty & Personal Care", Image = "2adc63c1-cd44-408e-9207-32f4fbef94ad.jpg" }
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
