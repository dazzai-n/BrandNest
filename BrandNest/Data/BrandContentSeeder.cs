using BrandNest.Models;
using BrandNest.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace BrandNest.Data;

/// <summary>
/// Demo data for the brand-side features (R2 brand pages; later R3-R5 content).
/// Called from DbSeeder in Development. Idempotent: it only creates missing rows and seeds a brand page
/// only while it is still blank, so edits made through the app are never overwritten.
/// </summary>
public static class BrandContentSeeder
{
    public static async Task SeedAsync(AppDbContext context, ApplicationUser owner1, ApplicationUser owner2)
    {
        await SeedBrandPagesAsync(context, owner2);
    }

    // ---- R2: brand pages --------------------------------------------------------

    private static async Task SeedBrandPagesAsync(AppDbContext context, ApplicationUser owner2)
    {
        // A third demo brand (Food) so the directory has more than one category.
        // No Beauty brand is added on purpose: R12 test #30 expects inf3 (Beauty) to find no brands.
        var foodCat = await context.Categories.FirstAsync(c => c.Name == "Food");
        if (!await context.Brands.AnyAsync(b => b.Name == "Fresh Bites"))
        {
            context.Brands.Add(new Brand
            {
                Name = "Fresh Bites",
                Description = "Healthy snacks and meal kits made from local ingredients.",
                IsVerified = false,
                CategoryId = foodCat.Id,
                OwnerId = owner2.Id,
                CollaborationBudget = 1000m
            });
            await context.SaveChangesAsync();
        }

        await FillPageAsync(context, "Urban Threads",
            tagline: "Streetwear for the city, made to last.",
            about: "Urban Threads designs everyday streetwear with sustainable fabrics.\nEvery drop is produced in small batches to reduce waste.",
            primary: "#1F2937", secondary: "#F59E0B",
            email: "hello@urbanthreads.test", phone: "+1 212 555 0101",
            website: "https://urbanthreads.example.com",
            instagram: "https://instagram.com/urbanthreads", tiktok: "https://tiktok.com/@urbanthreads");

        await FillPageAsync(context, "GadgetHub",
            tagline: "Smart gadgets, honest prices.",
            about: "GadgetHub curates consumer electronics and accessories: smartwatches, earbuds, chargers and smart-home kits.",
            primary: "#0F172A", secondary: "#22D3EE",
            email: "support@gadgethub.test", phone: "+44 20 5555 0102",
            website: "https://gadgethub.example.com",
            instagram: null, tiktok: null, youtube: "https://youtube.com/@gadgethub", x: "https://x.com/gadgethub");

        await FillPageAsync(context, "Fresh Bites",
            tagline: "Good food, fast.",
            about: "Fresh Bites makes healthy snack boxes and weekly meal kits from local farms.",
            primary: "#14532D", secondary: "#84CC16",
            email: "hi@freshbites.test", phone: null,
            website: "https://freshbites.example.com",
            instagram: "https://instagram.com/freshbites", tiktok: null, facebook: "https://facebook.com/freshbites");
    }

    /// <summary>Creates the page if missing, or fills it while it is still blank (never overwrites an owner's edits).</summary>
    private static async Task FillPageAsync(AppDbContext context, string brandName,
        string tagline, string about, string primary, string secondary, string? email, string? phone,
        string? website, string? instagram, string? tiktok,
        string? youtube = null, string? x = null, string? facebook = null)
    {
        var brand = await context.Brands.FirstOrDefaultAsync(b => b.Name == brandName);
        if (brand == null) return;

        var page = await context.BrandPages.FirstOrDefaultAsync(p => p.BrandId == brand.Id);
        if (page == null)
        {
            page = new BrandPage { BrandId = brand.Id, UpdatedAt = DateTime.UtcNow };
            context.BrandPages.Add(page);
        }

        else
        {
            // Only seed a page that is still blank, so a field the owner cleared on purpose is not refilled.
            var customized = page.Tagline != null || page.About != null
                             || (page.PrimaryColor != null && page.PrimaryColor != BrandColors.DefaultPrimary);
            if (customized) return;
        }

        page.PrimaryColor = primary;
        page.SecondaryColor = secondary;
        page.Tagline = tagline;
        page.About = about;
        page.ContactEmail ??= email;
        page.ContactPhone ??= phone;
        page.WebsiteUrl ??= website;
        page.InstagramUrl ??= instagram;
        page.TikTokUrl ??= tiktok;
        page.YouTubeUrl ??= youtube;
        page.XUrl ??= x;
        page.FacebookUrl ??= facebook;
        page.UpdatedAt = DateTime.UtcNow;

        await context.SaveChangesAsync();
    }
}
