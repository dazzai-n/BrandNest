using BrandNest.Models;
using BrandNest.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace BrandNest.Data;

/// <summary>
/// Demo data for the brand-side features (R2 brand pages, R3 products and collections, R4 campaigns, R5 events).
/// Called from DbSeeder in Development. Idempotent: it only creates missing rows and seeds a brand page
/// only while it is still blank, so edits made through the app are never overwritten.
/// </summary>
public static class BrandContentSeeder
{
    public static async Task SeedAsync(AppDbContext context, ApplicationUser owner1, ApplicationUser owner2)
    {
        await SeedBrandPagesAsync(context, owner2);
        await SeedCatalogAsync(context);
        await SeedCampaignsAsync(context);
        await SeedEventsAsync(context);
    }

    // ---- R5: events and announcements -------------------------------------------------

    /// <summary>
    /// Per brand: one past event, one upcoming event and one scheduled (not yet published) announcement.
    /// Only for a brand that has no events yet. Times are site (server) local time.
    /// </summary>
    private static async Task SeedEventsAsync(AppDbContext context)
    {
        var today = DateTime.Today;

        await SeedBrandEventsAsync(context, "Urban Threads",
            past: ("Pop-up Store Opening", EventType.Launch, "Brooklyn, NY", today.AddDays(-20).AddHours(11)),
            upcoming: ("Winter Drop Sample Sale", EventType.Sale, "Urban Threads Studio, New York", today.AddDays(5).AddHours(10)),
            scheduled: ("Spring Essentials Preview", "Sneak peek of our spring line, coming soon.", today.AddDays(25).AddHours(9), today.AddDays(10).AddHours(9)));

        await SeedBrandEventsAsync(context, "GadgetHub",
            past: ("Pulse Smartwatch Launch Stream", EventType.Launch, "Online", today.AddDays(-12).AddHours(18)),
            upcoming: ("Smartwatch Week Flash Sale", EventType.Sale, "Online store", today.AddDays(3).AddHours(12)),
            scheduled: ("AirBeat 2 Announcement", "Our next-generation earbuds are almost here.", today.AddDays(40).AddHours(17), today.AddDays(14).AddHours(9)));

        await SeedBrandEventsAsync(context, "Fresh Bites",
            past: ("Farmers Market Tasting", EventType.Other, "Union Square Market", today.AddDays(-6).AddHours(9)),
            upcoming: ("Healthy January Kickoff", EventType.Announcement, "Online", today.AddDays(8).AddHours(8)),
            scheduled: ("Meal Kit Launch Date", "Weekly meal kits launch next month.", today.AddDays(35).AddHours(8), today.AddDays(20).AddHours(8)));
    }

    private static async Task SeedBrandEventsAsync(AppDbContext context, string brandName,
        (string Title, EventType Type, string Location, DateTime Start) past,
        (string Title, EventType Type, string Location, DateTime Start) upcoming,
        (string Title, string Description, DateTime Start, DateTime PublishAt) scheduled)
    {
        var brand = await context.Brands.FirstOrDefaultAsync(b => b.Name == brandName);
        if (brand == null || await context.Events.AnyAsync(e => e.BrandId == brand.Id)) return;

        context.Events.AddRange(
            new BrandEvent
            {
                BrandId = brand.Id, Title = past.Title, Type = past.Type, Location = past.Location,
                Description = "Thanks to everyone who came by!", StartDate = past.Start, EndDate = past.Start.AddHours(6)
            },
            new BrandEvent
            {
                BrandId = brand.Id, Title = upcoming.Title, Type = upcoming.Type, Location = upcoming.Location,
                Description = "Join us. Members get early access.", StartDate = upcoming.Start, EndDate = upcoming.Start.AddDays(2).AddHours(8)
            },
            new BrandEvent
            {
                BrandId = brand.Id, Title = scheduled.Title, Type = EventType.Announcement,
                Description = scheduled.Description, StartDate = scheduled.Start, PublishAt = scheduled.PublishAt
            });
        await context.SaveChangesAsync();
    }

    // ---- R4: campaigns and promotions ----------------------------------------------

    /// <summary>
    /// Per brand: one Active campaign with a promotion, one Draft and one Completed campaign (so R8/R10
    /// have finished campaigns to work with). Only for a brand that has no campaigns yet.
    /// </summary>
    private static async Task SeedCampaignsAsync(AppDbContext context)
    {
        var today = DateTime.UtcNow.Date;

        await SeedBrandCampaignsAsync(context, "Urban Threads", today,
            active: ("Winter Drop Launch", CampaignType.Launch, "Sell out the Winter Drop collection within 4 weeks.",
                     "Our heavyweight Winter Drop is here. Free shipping on all hoodies and vests while the launch runs."),
            promo: ("Launch week discount", "WINTER15", 15),
            draft: ("Spring Essentials", CampaignType.Seasonal, "Grow newsletter sign-ups by 500."),
            completed: ("Back to School", CampaignType.Discount, "Increase student orders by 20%."));

        await SeedBrandCampaignsAsync(context, "GadgetHub", today,
            active: ("Smartwatch Week", CampaignType.Discount, "Sell 300 Pulse Smartwatches.",
                     "Our biggest smartwatch discount of the year, plus a free strap with every watch."),
            promo: ("Smartwatch deal", "PULSE20", 20),
            draft: ("Earbuds Awareness", CampaignType.Awareness, "Reach 100k people with the AirBeat video."),
            completed: ("Summer Tech Sale", CampaignType.Seasonal, "Clear 80% of summer stock."));

        await SeedBrandCampaignsAsync(context, "Fresh Bites", today,
            active: ("Healthy January", CampaignType.Awareness, "Get 1,000 people to try a snack box.",
                     "Start the year right: first snack box at a special price."),
            promo: ("First box offer", "FRESH10", 10),
            draft: ("Meal Kit Launch", CampaignType.Launch, "200 meal-kit subscriptions in the first month."),
            completed: ("Office Snack Trial", CampaignType.Discount, "Sign up 20 offices."));
    }

    private static async Task SeedBrandCampaignsAsync(AppDbContext context, string brandName, DateTime today,
        (string Title, CampaignType Type, string Goal, string Description) active,
        (string Title, string Code, int Discount) promo,
        (string Title, CampaignType Type, string Goal) draft,
        (string Title, CampaignType Type, string Goal) completed)
    {
        var brand = await context.Brands.FirstOrDefaultAsync(b => b.Name == brandName);
        if (brand == null || await context.Campaigns.AnyAsync(c => c.BrandId == brand.Id)) return;

        var running = new Campaign
        {
            BrandId = brand.Id, Title = active.Title, Type = active.Type, Status = CampaignStatus.Active,
            Goal = active.Goal, Description = active.Description,
            StartDate = today.AddDays(-7), EndDate = today.AddDays(21), CreatedAt = DateTime.UtcNow.AddDays(-10)
        };
        running.Promotions.Add(new Promotion
        {
            Title = promo.Title, Code = promo.Code, DiscountPercent = promo.Discount,
            Description = "Use the code at checkout on the brand's store.",
            ValidFrom = today.AddDays(-7), ValidTo = today.AddDays(7)
        });

        context.Campaigns.AddRange(
            running,
            new Campaign
            {
                BrandId = brand.Id, Title = draft.Title, Type = draft.Type, Status = CampaignStatus.Draft,
                Goal = draft.Goal, StartDate = today.AddDays(30), EndDate = today.AddDays(60), CreatedAt = DateTime.UtcNow.AddDays(-2)
            },
            new Campaign
            {
                BrandId = brand.Id, Title = completed.Title, Type = completed.Type, Status = CampaignStatus.Completed,
                Goal = completed.Goal, StartDate = today.AddDays(-90), EndDate = today.AddDays(-60), CreatedAt = DateTime.UtcNow.AddDays(-100)
            });
        await context.SaveChangesAsync();
    }

    // ---- R3: products and collections -------------------------------------------

    private static async Task SeedCatalogAsync(AppDbContext context)
    {
        await SeedBrandCatalogAsync(context, "Urban Threads",
            ("Winter Drop", "Heavyweight layers for cold city days.", new[]
            {
                ("Oversized Hoodie", "450 gsm organic cotton hoodie with a relaxed fit.", 79.00m),
                ("Puffer Vest", "Recycled-fill puffer vest, water-repellent.", 119.00m),
            }),
            ("Essentials", "Everyday basics that go with everything.", new[]
            {
                ("Classic Tee", "Organic cotton tee, regular fit.", 29.00m),
                ("Cargo Pants", "Relaxed cargo pants with six pockets.", 89.00m),
            }),
            new[] { ("Canvas Tote Bag", "Heavy canvas tote with inner pocket.", 24.00m) });

        await SeedBrandCatalogAsync(context, "GadgetHub",
            ("Wearables", "Smartwatches and fitness bands.", new[]
            {
                ("Pulse Smartwatch", "AMOLED smartwatch with heart-rate and sleep tracking.", 199.00m),
                ("FitBand Lite", "Slim fitness band with 14-day battery life.", 49.00m),
            }),
            ("Audio", "Earbuds and speakers.", new[]
            {
                ("AirBeat Earbuds", "Wireless earbuds with active noise cancelling.", 129.00m),
                ("Boom Mini Speaker", "Pocket Bluetooth speaker, IPX7 waterproof.", 39.00m),
            }),
            new[] { ("65W GaN Charger", "Compact USB-C fast charger with two ports.", 45.00m) });

        await SeedBrandCatalogAsync(context, "Fresh Bites",
            ("Snack Boxes", "Curated healthy snack boxes.", new[]
            {
                ("Office Snack Box", "24 healthy snacks for the office week.", 34.00m),
                ("Protein Box", "High-protein bars, nuts and jerky.", 39.00m),
            }),
            ("Meal Kits", "Weekly meal kits from local farms.", new[]
            {
                ("Veggie Meal Kit", "Three vegetarian dinners for two.", 54.00m),
                ("Family Meal Kit", "Four dinners for a family of four.", 89.00m),
            }),
            Array.Empty<(string, string, decimal)>());
    }

    /// <summary>Seeds two collections and their products, plus ungrouped products, only for a brand
    /// that has no products and no collections yet (so an owner's catalogue is never changed).</summary>
    private static async Task SeedBrandCatalogAsync(AppDbContext context, string brandName,
        (string Name, string Description, (string Name, string Description, decimal Price)[] Products) first,
        (string Name, string Description, (string Name, string Description, decimal Price)[] Products) second,
        (string Name, string Description, decimal Price)[] ungrouped)
    {
        var brand = await context.Brands.FirstOrDefaultAsync(b => b.Name == brandName);
        if (brand == null) return;
        if (await context.Products.AnyAsync(p => p.BrandId == brand.Id) ||
            await context.Collections.AnyAsync(c => c.BrandId == brand.Id)) return;

        var created = DateTime.UtcNow.AddDays(-30);
        foreach (var group in new[] { first, second })
        {
            var collection = new Collection { BrandId = brand.Id, Name = group.Name, Description = group.Description, CreatedAt = created };
            context.Collections.Add(collection);
            foreach (var p in group.Products)
            {
                created = created.AddHours(6);
                context.Products.Add(new Product
                {
                    BrandId = brand.Id, Collection = collection, Name = p.Name, Description = p.Description,
                    Price = p.Price, IsAvailable = true, CreatedAt = created
                });
            }
        }
        foreach (var p in ungrouped)
        {
            created = created.AddHours(6);
            context.Products.Add(new Product
            {
                BrandId = brand.Id, Name = p.Name, Description = p.Description,
                Price = p.Price, IsAvailable = true, CreatedAt = created
            });
        }
        await context.SaveChangesAsync();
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
