using FinalProject.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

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

        public static async Task SeedDemoCatalogAsync(IServiceProvider serviceProvider)
        {
            var context = serviceProvider.GetRequiredService<ApplicationDbContext>();
            if (await context.Products.AnyAsync())
                return;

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
                (Name: "إلكترونيات", Description: "أجهزة وإكسسوارات تقنية"),
                (Name: "منزل ومطبخ", Description: "احتياجات عملية للمنزل"),
                (Name: "رياضة", Description: "معدات ونشاطات رياضية"),
                (Name: "أزياء", Description: "ملابس وإكسسوارات يومية")
            };
            var categories = new Dictionary<string, Category>();
            foreach (var definition in categoryDefinitions)
            {
                var category = await context.Categories.FirstOrDefaultAsync(c => c.Name == definition.Name);
                if (category == null)
                {
                    category = new Category { Name = definition.Name, Description = definition.Description };
                    context.Categories.Add(category);
                }
                categories[definition.Name] = category;
            }
            await context.SaveChangesAsync();

            var catalog = new[]
            {
                new { Name = "سماعة لاسلكية", Description = "سماعة بلوتوث مريحة بصوت واضح وبطارية تدوم طوال اليوم.", Price = 1250m, Quantity = 24, Category = "إلكترونيات", Image = "OIP.webp" },
                new { Name = "ساعة ذكية رياضية", Description = "ساعة لمتابعة النشاط اليومي ومعدل نبضات القلب والإشعارات.", Price = 2199m, Quantity = 16, Category = "إلكترونيات", Image = "OIP (1).webp" },
                new { Name = "حقيبة ظهر عملية", Description = "حقيبة متعددة الجيوب مناسبة للدراسة والعمل والتنقل.", Price = 890m, Quantity = 18, Category = "أزياء", Image = "s-l225.webp" },
                new { Name = "مصباح مكتب LED", Description = "إضاءة مكتبية موفرة للطاقة مع تصميم بسيط يناسب أي مساحة.", Price = 540m, Quantity = 30, Category = "منزل ومطبخ", Image = "images.jpg" },
                new { Name = "زجاجة مياه رياضية", Description = "زجاجة خفيفة قابلة لإعادة الاستخدام للتمرين والخروج.", Price = 260m, Quantity = 42, Category = "رياضة", Image = "OIP (2).webp" },
                new { Name = "سماعة رأس للألعاب", Description = "سماعة رأس بوسائد مريحة وميكروفون للمكالمات والألعاب.", Price = 1749m, Quantity = 12, Category = "إلكترونيات", Image = "2adc63c1-cd44-408e-9207-32f4fbef94ad.jpg" }
            };

            foreach (var item in catalog)
            {
                context.Products.Add(new Product
                {
                    Name = item.Name,
                    Description = item.Description,
                    Price = item.Price,
                    AvailableQuantity = item.Quantity,
                    CategoryId = categories[item.Category].Id,
                    SellerId = seller.Id,
                    ImagePath = item.Image
                });
            }

            await context.SaveChangesAsync();
        }
    }
}
