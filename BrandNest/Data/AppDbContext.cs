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
    }
}
