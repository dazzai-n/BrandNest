using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using MySql.EntityFrameworkCore.Extensions;
using BrandNest.Models;

namespace BrandNest.Data;

/// <summary>
/// Application database context combining ASP.NET Core Identity tables with BrandNest entities.
/// </summary>
public class AppDbContext : IdentityDbContext<ApplicationUser>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Category> Categories { get; set; }
    public DbSet<Brand> Brands { get; set; }
    public DbSet<InfluencerProfile> InfluencerProfiles { get; set; }
    public DbSet<Notification> Notifications { get; set; }
    public DbSet<CollaborationProposal> CollaborationProposals { get; set; }
    public DbSet<ProposalNegotiationEntry> ProposalNegotiationEntries { get; set; }
    public DbSet<Collaboration> Collaborations { get; set; }
    public DbSet<Deliverable> Deliverables { get; set; }
    public DbSet<CollaborationActivity> CollaborationActivities { get; set; }
    public DbSet<VerificationRequest> VerificationRequests { get; set; }
    public DbSet<VerificationEvent> VerificationEvents { get; set; }
    public DbSet<Complaint> Complaints { get; set; }
    public DbSet<ComplaintEvent> ComplaintEvents { get; set; }
    public DbSet<BrandPage> BrandPages { get; set; }
    public DbSet<Collection> Collections { get; set; }
    public DbSet<Product> Products { get; set; }
    public DbSet<Campaign> Campaigns { get; set; }
    public DbSet<Promotion> Promotions { get; set; }
    public DbSet<BrandEvent> Events { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Prevent MySQL "key too long" errors on indexed Identity string columns.
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            foreach (var property in entityType.GetProperties())
            {
                if (property.ClrType == typeof(string) && property.IsKey())
                {
                    property.SetMaxLength(191);
                }
            }
        }

        modelBuilder.Entity<Brand>(b =>
        {
            b.HasOne(x => x.Category)
             .WithMany()
             .HasForeignKey(x => x.CategoryId)
             .OnDelete(DeleteBehavior.Restrict);

            b.HasOne(x => x.Owner)
             .WithMany()
             .HasForeignKey(x => x.OwnerId)
             .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<InfluencerProfile>(b =>
        {
            b.HasOne(x => x.User)
             .WithMany()
             .HasForeignKey(x => x.UserId)
             .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Notification>(b =>
        {
            b.HasOne(x => x.User)
             .WithMany()
             .HasForeignKey(x => x.UserId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        // R13: Collaboration proposals and their negotiation history.
        // Restrict delete everywhere so history is never destroyed by a cascade.
        modelBuilder.Entity<CollaborationProposal>(b =>
        {
            b.HasOne(x => x.Brand)
             .WithMany()
             .HasForeignKey(x => x.BrandId)
             .OnDelete(DeleteBehavior.Restrict);

            b.HasOne(x => x.InfluencerProfile)
             .WithMany()
             .HasForeignKey(x => x.InfluencerProfileId)
             .OnDelete(DeleteBehavior.Restrict);

            b.HasOne(x => x.LastOfferByUser)
             .WithMany()
             .HasForeignKey(x => x.LastOfferBy)
             .OnDelete(DeleteBehavior.Restrict);

            b.HasMany(x => x.Entries)
             .WithOne(x => x.Proposal)
             .HasForeignKey(x => x.ProposalId)
             .OnDelete(DeleteBehavior.Restrict);

            // Concurrency token is a Guid rotated on each transition (see service).
            b.Property(x => x.ConcurrencyToken).IsConcurrencyToken();
        });

        modelBuilder.Entity<ProposalNegotiationEntry>(b =>
        {
            b.HasOne(x => x.Sender)
             .WithMany()
             .HasForeignKey(x => x.SenderUserId)
             .OnDelete(DeleteBehavior.Restrict);
        });

        // R14: Collaboration tracking. Restrict deletes everywhere; history is append-only.
        modelBuilder.Entity<Collaboration>(b =>
        {
            b.HasOne(x => x.Proposal)
             .WithMany()
             .HasForeignKey(x => x.ProposalId)
             .OnDelete(DeleteBehavior.Restrict);

            // One collaboration per proposal.
            b.HasIndex(x => x.ProposalId).IsUnique();

            b.HasMany(x => x.Deliverables)
             .WithOne(x => x.Collaboration)
             .HasForeignKey(x => x.CollaborationId)
             .OnDelete(DeleteBehavior.Restrict);

            b.HasMany(x => x.Activities)
             .WithOne(x => x.Collaboration)
             .HasForeignKey(x => x.CollaborationId)
             .OnDelete(DeleteBehavior.Restrict);

            b.Property(x => x.ConcurrencyToken).IsConcurrencyToken();
        });

        modelBuilder.Entity<CollaborationActivity>(b =>
        {
            b.HasOne(x => x.User)
             .WithMany()
             .HasForeignKey(x => x.UserId)
             .OnDelete(DeleteBehavior.Restrict);
        });

        // R19: brand verification requests and their append-only history.
        // Restrict deletes everywhere so the audit trail is never cascade-deleted.
        modelBuilder.Entity<VerificationRequest>(b =>
        {
            b.HasOne(x => x.Brand)
             .WithMany()
             .HasForeignKey(x => x.BrandId)
             .OnDelete(DeleteBehavior.Restrict);

            b.HasOne(x => x.SubmittedByUser)
             .WithMany()
             .HasForeignKey(x => x.SubmittedByUserId)
             .OnDelete(DeleteBehavior.Restrict);

            b.HasOne(x => x.ReviewedByUser)
             .WithMany()
             .HasForeignKey(x => x.ReviewedByUserId)
             .OnDelete(DeleteBehavior.Restrict);

            b.HasMany(x => x.Events)
             .WithOne(x => x.Request)
             .HasForeignKey(x => x.RequestId)
             .OnDelete(DeleteBehavior.Restrict);

            // Queue/lookup indexes (int/short keys only, so no MySQL key-length issue).
            b.HasIndex(x => x.BrandId);
            b.HasIndex(x => x.Status);

            b.Property(x => x.ConcurrencyToken).IsConcurrencyToken();
        });

        modelBuilder.Entity<VerificationEvent>(b =>
        {
            b.HasOne(x => x.Actor)
             .WithMany()
             .HasForeignKey(x => x.ActorUserId)
             .OnDelete(DeleteBehavior.Restrict);
        });

        // R20: complaints and their append-only history.
        // Restrict deletes everywhere so the audit trail is never cascade-deleted.
        modelBuilder.Entity<Complaint>(b =>
        {
            b.HasOne(x => x.Brand)
             .WithMany()
             .HasForeignKey(x => x.TargetId)
             .OnDelete(DeleteBehavior.Restrict);

            b.HasOne(x => x.Reporter)
             .WithMany()
             .HasForeignKey(x => x.ReporterUserId)
             .OnDelete(DeleteBehavior.Restrict);

            b.HasOne(x => x.HandledByUser)
             .WithMany()
             .HasForeignKey(x => x.HandledByUserId)
             .OnDelete(DeleteBehavior.Restrict);

            b.HasMany(x => x.Events)
             .WithOne(x => x.Complaint)
             .HasForeignKey(x => x.ComplaintId)
             .OnDelete(DeleteBehavior.Restrict);

            // Queue/lookup indexes (int/short keys only, so no MySQL key-length issue).
            b.HasIndex(x => x.TargetId);
            b.HasIndex(x => x.Status);

            b.Property(x => x.ConcurrencyToken).IsConcurrencyToken();
        });

        modelBuilder.Entity<ComplaintEvent>(b =>
        {
            b.HasOne(x => x.Actor)
             .WithMany()
             .HasForeignKey(x => x.ActorUserId)
             .OnDelete(DeleteBehavior.Restrict);
        });

        // R2: one identity page per brand (unique BrandId). Deleting a brand removes its page.
        modelBuilder.Entity<BrandPage>(b =>
        {
            b.HasOne(x => x.Brand)
             .WithMany()
             .HasForeignKey(x => x.BrandId)
             .OnDelete(DeleteBehavior.Cascade);

            b.HasIndex(x => x.BrandId).IsUnique();
        });

        // R3: products and collections. Brand links are Restrict (brand content is never cascade-deleted);
        // deleting a collection keeps its products and only clears their CollectionId.
        modelBuilder.Entity<Collection>(b =>
        {
            b.HasOne(x => x.Brand)
             .WithMany()
             .HasForeignKey(x => x.BrandId)
             .OnDelete(DeleteBehavior.Restrict);

            b.HasIndex(x => new { x.BrandId, x.Name }).IsUnique();
        });

        modelBuilder.Entity<Product>(b =>
        {
            b.HasOne(x => x.Brand)
             .WithMany()
             .HasForeignKey(x => x.BrandId)
             .OnDelete(DeleteBehavior.Restrict);

            b.HasOne(x => x.Collection)
             .WithMany(c => c.Products)
             .HasForeignKey(x => x.CollectionId)
             .OnDelete(DeleteBehavior.SetNull);

            b.HasIndex(x => x.Price);
        });

        // R4: campaigns (Restrict from Brand, so campaign history used by R8/R10 is never cascade-deleted)
        // and their promotions (deleted together with a Draft campaign).
        modelBuilder.Entity<Campaign>(b =>
        {
            b.HasOne(x => x.Brand)
             .WithMany()
             .HasForeignKey(x => x.BrandId)
             .OnDelete(DeleteBehavior.Restrict);

            b.HasMany(x => x.Promotions)
             .WithOne(x => x.Campaign)
             .HasForeignKey(x => x.CampaignId)
             .OnDelete(DeleteBehavior.Cascade);

            b.HasIndex(x => x.Status);
            b.Property(x => x.ConcurrencyToken).IsConcurrencyToken();
        });

        // R5: brand events / announcements (Restrict from Brand; indexed for timeline and calendar queries).
        modelBuilder.Entity<BrandEvent>(b =>
        {
            b.HasOne(x => x.Brand)
             .WithMany()
             .HasForeignKey(x => x.BrandId)
             .OnDelete(DeleteBehavior.Restrict);

            b.HasIndex(x => new { x.BrandId, x.StartDate });
            b.HasIndex(x => x.StartDate);
        });
    }
}
