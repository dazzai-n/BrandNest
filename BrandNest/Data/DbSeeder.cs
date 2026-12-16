using System;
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
                gadgetHub = new Brand
                
                {
                    Name = "GadgetHub",
                    Description = "Consumer electronics and accessories.",
                    IsVerified = false,
                    CategoryId = techCat.Id,
                    OwnerId = brandOwner2.Id,
                    CollaborationBudget = 3000m
                };
                context.Brands.Add(gadgetHub);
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

            // --- Demo collaboration proposals (R13) ---
            // Idempotent: create only if missing, never overwrite existing rows.
            var inf1Profile = await context.InfluencerProfiles.FirstAsync(p => p.UserId == influencer1.Id);
            var inf2Profile = await context.InfluencerProfiles.FirstAsync(p => p.UserId == influencer2.Id);
            var inf3Profile = await context.InfluencerProfiles.FirstAsync(p => p.UserId == influencer3.Id);

            // Open (Pending) proposal: GadgetHub -> Influencer Two (Tech).
            await SeedProposalAsync(context, gadgetHub!.Id, inf2Profile.Id,
                "GadgetHub Product Launch",
                "Review the new smartwatch line and produce a short video.",
                "1 YouTube review + 2 Instagram stories.",
                2500m, DateTime.UtcNow.AddDays(21),
                ProposalStatus.Pending, brandOwner2.Id, influencer2.Id);

            // Final (Accepted) proposal: Urban Threads -> Influencer Three (Beauty).
            await SeedProposalAsync(context, urbanThreads!.Id, inf3Profile.Id,
                "Holiday Beauty Collab",
                "Create a holiday makeup tutorial featuring our new palette.",
                "1 Instagram post + 1 TikTok.",
                800m, DateTime.UtcNow.AddDays(14),
                ProposalStatus.Accepted, brandOwner1.Id, influencer3.Id);

            await context.SaveChangesAsync();

            // R14: backfill Collaborations for any existing Accepted proposals (idempotent;
            // adds a "Collaboration started" activity but does not notify anyone).
            var collaborationService = scope.ServiceProvider.GetRequiredService<Services.ICollaborationService>();
            await collaborationService.BackfillAsync();

            // R19: idempotent demo verification requests (never overwrite existing rows).
            // GadgetHub (not verified, owner2): one Pending request with its Submitted event.
            await SeedVerificationAsync(context, gadgetHub!.Id, "GadgetHub LLC",
                VerificationStatus.Pending, brandOwner2.Id, null, DateTime.UtcNow);
            // Urban Threads (already verified, owner1): an Approved request with full history.
            await SeedVerificationAsync(context, urbanThreads!.Id, "Urban Threads Inc",
                VerificationStatus.Approved, brandOwner1.Id, admin.Id, DateTime.UtcNow);

            // R20: idempotent demo complaints (never overwrite existing rows).
            // An Open complaint from member against GadgetHub (FakeBrand).
            await SeedComplaintAsync(context, member.Id, gadgetHub!.Id, ComplaintReason.FakeBrand,
                "This brand appears to be selling counterfeit products. The electronics look like rebranded cheap imports with fake certifications. Multiple customers have reported receiving non-functional items.",
                ComplaintStatus.Open, null, DateTime.UtcNow);
            // A Resolved complaint from inf1 against GadgetHub (MisleadingInformation) with BrandOwnerWarned action.
            await SeedComplaintAsync(context, influencer1.Id, gadgetHub!.Id, ComplaintReason.MisleadingInformation,
                "The product description claims 'premium quality components' but the actual product uses budget components. The marketing photos show a different design than what ships.",
                ComplaintStatus.Resolved, admin.Id, DateTime.UtcNow, ComplaintAction.BrandOwnerWarned,
                "After review, the brand owner has been warned to update product descriptions to match actual specifications. No verification revocation at this time.");

            // R2-R5: brand pages and brand content (idempotent; never overwrites owner edits).
            await BrandContentSeeder.SeedAsync(context, brandOwner1, brandOwner2);
            // R2: every brand gets an (empty) page if it still has none.
            var brandPageService = scope.ServiceProvider.GetRequiredService<Services.IBrandPageService>();
            await brandPageService.BackfillPagesAsync();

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

    private static async Task SeedProposalAsync(
        AppDbContext context,
        int brandId,
        int influencerProfileId,
        string title,
        string requirements,
        string deliverables,
        decimal budget,
        DateTime deadline,
        ProposalStatus status,
        string creatorUserId,
        string influencerUserId)
    {
        // Idempotent: skip if a proposal with the same brand/influencer/title exists.
        var exists = await context.CollaborationProposals.AnyAsync(p =>
            p.BrandId == brandId && p.InfluencerProfileId == influencerProfileId && p.Title == title);
        if (exists) return;

        var now = DateTime.UtcNow;
        var proposal = new CollaborationProposal
        {
            BrandId = brandId,
            InfluencerProfileId = influencerProfileId,
            Title = title,
            Requirements = requirements,
            ContentDeliverables = deliverables,
            Budget = budget,
            Deadline = deadline,
            Status = status,
            LastOfferBy = creatorUserId,
            CreatedAt = now,
            UpdatedAt = now,
            ConcurrencyToken = Guid.NewGuid()
        };
        context.CollaborationProposals.Add(proposal);

        // Creation entry.
        context.ProposalNegotiationEntries.Add(new ProposalNegotiationEntry
        {
            Proposal = proposal,
            SenderUserId = creatorUserId,
            EntryType = ProposalEntryType.Created,
            Message = requirements,
            ProposedBudget = budget,
            ProposedDeadline = deadline,
            CreatedAt = now
        });

        // If the demo proposal is Accepted, record the influencer's acceptance too.
        if (status == ProposalStatus.Accepted)
        {
            context.ProposalNegotiationEntries.Add(new ProposalNegotiationEntry
            {
                Proposal = proposal,
                SenderUserId = influencerUserId,
                EntryType = ProposalEntryType.Accept,
                Message = "Proposal accepted.",
                CreatedAt = now
            });
        }
    }

    /// <summary>R19: idempotently seed one verification request (with its history) for a brand.</summary>
    private static async Task SeedVerificationAsync(
        AppDbContext context, int brandId, string businessName,
        VerificationStatus status, string submitterUserId, string? reviewerUserId, DateTime now)
    {
        var exists = await context.VerificationRequests
            .AnyAsync(r => r.BrandId == brandId && r.BusinessName == businessName);
        if (exists) return;

        var request = new VerificationRequest
        {
            BrandId = brandId,
            SubmittedByUserId = submitterUserId,
            BusinessName = businessName,
            DocumentsDescription = "Business registration and tax documents provided for review.",
            Status = status,
            SubmittedAt = now,
            UpdatedAt = now,
            ConcurrencyToken = Guid.NewGuid()
        };
        if (status == VerificationStatus.Approved)
        {
            request.ReviewedByUserId = reviewerUserId;
            request.ReviewedAt = now;
        }
        context.VerificationRequests.Add(request);

        // Submitted event (always).
        context.VerificationEvents.Add(new VerificationEvent
        {
            Request = request,
            ActorUserId = submitterUserId,
            EventType = VerificationEventType.Submitted,
            CreatedAt = now
        });

        // Approved event (only for the approved demo request).
        if (status == VerificationStatus.Approved)
        {
            context.VerificationEvents.Add(new VerificationEvent
            {
                Request = request,
                ActorUserId = reviewerUserId!,
                EventType = VerificationEventType.Approved,
                CreatedAt = now
            });
        }

        await context.SaveChangesAsync();
    }

    /// <summary>R20: idempotently seed one complaint (with its history) for a brand.</summary>
    private static async Task SeedComplaintAsync(
        AppDbContext context,
        string reporterUserId,
        int brandId,
        ComplaintReason reason,
        string description,
        ComplaintStatus status,
        string? handledByUserId,
        DateTime now,
        ComplaintAction actionTaken = ComplaintAction.None,
        string? adminNote = null)
    {
        // Idempotent: key by reporter + brand + reason (stable unique values).
        var exists = await context.Complaints
            .AnyAsync(c => c.ReporterUserId == reporterUserId && c.TargetId == brandId && c.Reason == reason);
        if (exists) return;

        var complaint = new Complaint
        {
            ReporterUserId = reporterUserId,
            TargetType = ComplaintTargetType.Brand,
            TargetId = brandId,
            Reason = reason,
            Description = description,
            Status = status,
            ActionTaken = actionTaken,
            AdminNote = adminNote,
            HandledByUserId = handledByUserId,
            HandledAt = handledByUserId != null ? now : null,
            SubmittedAt = now,
            UpdatedAt = now,
            ConcurrencyToken = Guid.NewGuid()
        };
        context.Complaints.Add(complaint);

        // Submitted event (always).
        context.ComplaintEvents.Add(new ComplaintEvent
        {
            Complaint = complaint,
            ActorUserId = reporterUserId,
            EventType = ComplaintEventType.Submitted,
            CreatedAt = now
        });

        // Investigation/Resolved/Dismissed events.
        if (status == ComplaintStatus.UnderInvestigation)
        {
            context.ComplaintEvents.Add(new ComplaintEvent
            {
                Complaint = complaint,
                ActorUserId = handledByUserId!,
                EventType = ComplaintEventType.InvestigationStarted,
                CreatedAt = now
            });
        }
        else if (status == ComplaintStatus.Resolved)
        {
            context.ComplaintEvents.Add(new ComplaintEvent
            {
                Complaint = complaint,
                ActorUserId = handledByUserId!,
                EventType = ComplaintEventType.Resolved,
                Note = adminNote,
                CreatedAt = now
            });
        }
        else if (status == ComplaintStatus.Dismissed)
        {
            context.ComplaintEvents.Add(new ComplaintEvent
            {
                Complaint = complaint,
                ActorUserId = handledByUserId!,
                EventType = ComplaintEventType.Dismissed,
                Note = adminNote,
                CreatedAt = now
            });
        }

        await context.SaveChangesAsync();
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
