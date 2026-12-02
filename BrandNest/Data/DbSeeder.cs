using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using BrandNest.Models;

namespace BrandNest.Data;

/// <summary>
/// Seeds initial development data: roles, categories, demo users, brands, and influencer profiles.
/// Called once at startup in Development environment. Safe to run repeatedly (idempotent).
/// </summary>
public static class DbSeeder
{
    public static async Task SeedAsync(IServiceProvider services, ILogger logger)
    {
        using var scope = services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

        try
        {
            // Ensure database and migrations are applied.
            await context.Database.MigrateAsync();

            // --- Roles ---
            string[] roles = { "Admin", "BrandOwner", "Member", "Influencer" };
            foreach (var role in roles)
            {
                if (!await roleManager.RoleExistsAsync(role))
                {
                    await roleManager.CreateAsync(new IdentityRole(role));
                }
            }

            // --- Categories ---
            string[] categories = { "Fashion", "Food", "Tech", "Beauty" };
            foreach (var catName in categories)
            {
                if (!await context.Categories.AnyAsync(c => c.Name == catName))
                {
                    context.Categories.Add(new Category { Name = catName });
                }
            }
            await context.SaveChangesAsync();

            var categoryByName = await context.Categories.ToDictionaryAsync(c => c.Name);

            // --- Demo users ---
            const string password = "Demo@12345";

            // Admin
            var admin = await EnsureUserAsync(userManager, "admin@brandnest.test", "Admin User", UserRole.Admin, password);

            // Brand owners
            var brandOwner1 = await EnsureUserAsync(userManager, "owner1@brandnest.test", "Brand Owner One", UserRole.BrandOwner, password);
            var brandOwner2 = await EnsureUserAsync(userManager, "owner2@brandnest.test", "Brand Owner Two", UserRole.BrandOwner, password);

            // Member
            var member = await EnsureUserAsync(userManager, "member@brandnest.test", "Demo Member", UserRole.Member, password);

            // Influencers
            var influencer1 = await EnsureUserAsync(userManager, "inf1@brandnest.test", "Influencer One", UserRole.Influencer, password);
            var influencer2 = await EnsureUserAsync(userManager, "inf2@brandnest.test", "Influencer Two", UserRole.Influencer, password);
            var influencer3 = await EnsureUserAsync(userManager, "inf3@brandnest.test", "Influencer Three", UserRole.Influencer, password);

            // --- Brands ---
            var fashionCat = categoryByName["Fashion"];
            var techCat = categoryByName["Tech"];

            // Create only if missing. For existing rows, only fill CollaborationBudget
            // when it is null so user/team edits are never overwritten.
            var urbanThreads = await context.Brands.FirstOrDefaultAsync(b => b.Name == "Urban Threads");
            if (urbanThreads == null)
            {
                context.Brands.Add(new Brand
                {
                    Name = "Urban Threads",
                    Description = "Streetwear fashion brand.",
                    IsVerified = true,
                    CategoryId = fashionCat.Id,
                    OwnerId = brandOwner1.Id,
                    CollaborationBudget = 1500m
                });
            }
            else if (urbanThreads.CollaborationBudget == null)
            {
                urbanThreads.CollaborationBudget = 1500m;
                context.Brands.Update(urbanThreads);
            }

            var gadgetHub = await context.Brands.FirstOrDefaultAsync(b => b.Name == "GadgetHub");
            if (gadgetHub == null)
            {
                context.Brands.Add(new Brand
                {
                    Name = "GadgetHub",
                    Description = "Consumer electronics and accessories.",
                    IsVerified = false,
                    CategoryId = techCat.Id,
                    OwnerId = brandOwner2.Id,
                    CollaborationBudget = 3000m
                });
            }
            else if (gadgetHub.CollaborationBudget == null)
            {
                gadgetHub.CollaborationBudget = 3000m;
                context.Brands.Update(gadgetHub);
            }
            await context.SaveChangesAsync();

            // --- Influencer profiles ---
            // Create missing demo rows; for existing rows only fill null/empty fields.
            await FillInfluencerProfileAsync(context, influencer1.Id, "Fashion", "50k-100k", "New York, USA", "$500-$2000", 500m, 2000m, "Mostly Gen Z, fashion-focused.", "Fashion influencer passionate about streetwear and sustainable fashion. 5+ years creating content for major brands.", true);
            await FillInfluencerProfileAsync(context, influencer2.Id, "Tech", "100k-500k", "London, UK", "$1000-$5000", 1000m, 5000m, "Tech enthusiasts, gadget reviewers.", "Tech reviewer and YouTuber specializing in smartphones, laptops, and smart home devices. Honest reviews for tech-savvy audience.", true);
            await FillInfluencerProfileAsync(context, influencer3.Id, "Beauty", "10k-50k", "Toronto, Canada", "$200-$1000", 200m, 1000m, "Skincare and makeup community.", "Beauty content creator focusing on skincare routines, makeup tutorials, and product reviews for sensitive skin.", true);

            await context.SaveChangesAsync();
            logger.LogInformation("Database seeding completed.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "An error occurred while seeding the database.");
            throw;
        }
    }

    private static async Task FillInfluencerProfileAsync(
        AppDbContext context,
        string userId,
        string contentCategory,
        string audienceSize,
        string? location,
        string? budgetRange,
        decimal? budgetMin,
        decimal? budgetMax,
        string? audienceInfo,
        string? bio,
        bool isAvailable)
    {
        var profile = await context.InfluencerProfiles.FirstOrDefaultAsync(p => p.UserId == userId);
        if (profile == null)
        {
            // Create the missing demo row with full seed values.
            context.InfluencerProfiles.Add(new InfluencerProfile
            {
                UserId = userId,
                ContentCategory = contentCategory,
                AudienceSize = audienceSize,
                Location = location,
                BudgetRange = budgetRange,
                BudgetMin = budgetMin,
                BudgetMax = budgetMax,
                AudienceInfo = audienceInfo,
                Bio = bio,
                IsAvailable = isAvailable
            });
        }
        else
        {
            // Existing row: only fill fields that are currently null or empty.
            // Never overwrite values the user (or a teammate) already set.
            if (string.IsNullOrWhiteSpace(profile.ContentCategory)) profile.ContentCategory = contentCategory;
            if (string.IsNullOrWhiteSpace(profile.AudienceSize)) profile.AudienceSize = audienceSize;
            if (string.IsNullOrWhiteSpace(profile.Location)) profile.Location = location;
            if (string.IsNullOrWhiteSpace(profile.BudgetRange)) profile.BudgetRange = budgetRange;
            if (profile.BudgetMin == null) profile.BudgetMin = budgetMin;
            if (profile.BudgetMax == null) profile.BudgetMax = budgetMax;
            if (string.IsNullOrWhiteSpace(profile.AudienceInfo)) profile.AudienceInfo = audienceInfo;
            if (string.IsNullOrWhiteSpace(profile.Bio)) profile.Bio = bio;
            // IsAvailable is a non-nullable bool; for existing rows we leave the
            // stored value untouched so a user's availability choice is preserved.

            context.InfluencerProfiles.Update(profile);
        }
    }

    private static async Task<ApplicationUser> EnsureUserAsync(
        UserManager<ApplicationUser> userManager,
        string email,
        string name,
        UserRole role,
        string password)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user == null)
        {
            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                Name = name,
                Role = role,
                EmailConfirmed = true
            };
            await userManager.CreateAsync(user, password);
        }

        // Ensure role is assigned (idempotent).
        if (!await userManager.IsInRoleAsync(user, role.ToString()))
        {
            await userManager.AddToRoleAsync(user, role.ToString());
        }

        return user;
    }
}
