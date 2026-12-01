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

            if (!await context.Brands.AnyAsync(b => b.Name == "Urban Threads"))
            {
                context.Brands.Add(new Brand
                {
                    Name = "Urban Threads",
                    Description = "Streetwear fashion brand.",
                    IsVerified = true,
                    CategoryId = fashionCat.Id,
                    OwnerId = brandOwner1.Id
                });
            }

            if (!await context.Brands.AnyAsync(b => b.Name == "GadgetHub"))
            {
                context.Brands.Add(new Brand
                {
                    Name = "GadgetHub",
                    Description = "Consumer electronics and accessories.",
                    IsVerified = false,
                    CategoryId = techCat.Id,
                    OwnerId = brandOwner2.Id
                });
            }
            await context.SaveChangesAsync();

            // --- Influencer profiles ---
            if (!await context.InfluencerProfiles.AnyAsync(p => p.UserId == influencer1.Id))
            {
                context.InfluencerProfiles.Add(new InfluencerProfile
                {
                    UserId = influencer1.Id,
                    ContentCategory = "Fashion",
                    AudienceSize = "50k-100k",
                    Location = "New York, USA",
                    BudgetRange = "$500-$2000",
                    AudienceInfo = "Mostly Gen Z, fashion-focused."
                });
            }

            if (!await context.InfluencerProfiles.AnyAsync(p => p.UserId == influencer2.Id))
            {
                context.InfluencerProfiles.Add(new InfluencerProfile
                {
                    UserId = influencer2.Id,
                    ContentCategory = "Tech",
                    AudienceSize = "100k-500k",
                    Location = "London, UK",
                    BudgetRange = "$1000-$5000",
                    AudienceInfo = "Tech enthusiasts, gadget reviewers."
                });
            }

            if (!await context.InfluencerProfiles.AnyAsync(p => p.UserId == influencer3.Id))
            {
                context.InfluencerProfiles.Add(new InfluencerProfile
                {
                    UserId = influencer3.Id,
                    ContentCategory = "Beauty",
                    AudienceSize = "10k-50k",
                    Location = "Toronto, Canada",
                    BudgetRange = "$200-$1000",
                    AudienceInfo = "Skincare and makeup community."
                });
            }

            await context.SaveChangesAsync();
            logger.LogInformation("Database seeding completed.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "An error occurred while seeding the database.");
            throw;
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
