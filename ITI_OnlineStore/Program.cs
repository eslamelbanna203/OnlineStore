using FinalProject.Data;
using FinalProject.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using FinalProject.Services;
using System.Globalization;
using Microsoft.AspNetCore.Localization;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

// Database
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));

// Identity
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    options.Password.RequiredLength = 6;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequireUppercase = false;
    options.SignIn.RequireConfirmedAccount = false;
})
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();

// Suspended users: re-check the security stamp on every request so a suspension
// signs the user out immediately (default would be every 30 minutes).
builder.Services.Configure<SecurityStampValidatorOptions>(options =>
{
    options.ValidationInterval = TimeSpan.Zero;
});


builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
});

// Student 3 - Purchase Verification
builder.Services.AddScoped<IPurchaseVerifier, NoOrdersPurchaseVerifier>();

// Student 4 - Temporary handoff to the Orders module
//builder.Services.AddScoped<IOrderHandoff, PendingOrderHandoff>();
builder.Services.AddScoped<IOrderHandoff, OrderHandoff>();
builder.Services.AddScoped<OrderLifecycleService>();


// Student 6 - AI chatbot (API key comes from user-secrets / environment variables, never from source)
builder.Services.Configure<ChatbotOptions>(builder.Configuration.GetSection("Anthropic"));
builder.Services.AddHttpClient<IChatbotService, ChatbotService>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(30);
});

// The chatbot posts JSON with fetch(), so the anti-forgery token is read from a header.
builder.Services.AddAntiforgery(options => options.HeaderName = "RequestVerificationToken");

// Protects the paid API key from abuse (per IP address).
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("chat", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 15,
                Window = TimeSpan.FromMinutes(1)
            }));
});


var app = builder.Build();

var arabicCulture = new CultureInfo("ar-EG");
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(arabicCulture),
    SupportedCultures = new[] { arabicCulture },
    SupportedUICultures = new[] { arabicCulture }
});

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseRateLimiter();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

// Seed roles at startup
using (var scope = app.Services.CreateScope())
{
    if (app.Environment.IsDevelopment() && builder.Configuration.GetValue<bool>("Database:ApplyMigrationsOnStartup"))
    {
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await db.Database.MigrateAsync();
    }

    await DbInitializer.SeedRolesAsync(scope.ServiceProvider);
    await DbInitializer.SeedBootstrapAdminAsync(scope.ServiceProvider, builder.Configuration);

    if (app.Environment.IsDevelopment())
    {
        if (builder.Configuration.GetValue<bool>("DemoCatalog:Enabled"))
            await DbInitializer.SeedDemoCatalogAsync(scope.ServiceProvider);
    }
}

app.Run();
