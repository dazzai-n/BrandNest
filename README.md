# BrandNest

CSE470 — Software Engineering. A multi-brand identity, discovery, and engagement hub.

## Tech Stack

- **Backend:** ASP.NET Core MVC (.NET 10 LTS, `net10.0`)
- **Frontend:** Razor views (`.cshtml`), server-rendered, Bootstrap 5 (via CDN)
- **ORM:** Entity Framework Core 10.0.15
- **Database:** MySQL Community Server (provider: MySql.EntityFrameworkCore 10.0.12 by Oracle)
- **Authentication:** ASP.NET Core Identity with role-based authorization
- **Roles:** Admin, BrandOwner, Member, Influencer (Guest = unauthenticated visitor)

## Prerequisites

- .NET 10 SDK (version 10.0.404, pinned via `global.json`)
- MySQL Community Server running on `localhost:3306`
- A MySQL database named `brandnest_db` (created automatically by migration)

## Configure the Connection String

The real connection string (with password) goes in `appsettings.Development.json`, which is git-ignored and must never be committed.

File: `BrandNest/appsettings.Development.json`
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "server=localhost;port=3306;database=brandnest_db;user=root;password=YOUR_PASSWORD"
  }
}
```

`appsettings.json` contains a placeholder (`CHANGE_ME`) and is committed.

## How to Run

1. Clone the repository.
2. Make sure `appsettings.Development.json` has your MySQL password.
3. Run `dotnet build` to verify compilation.
4. Run `dotnet run` (or `dotnet run --project BrandNest`) from the repo root.
5. Open https://localhost:5001 (or the URL shown in the console).

The app targets .NET 10. Use `global.json` to pin the SDK:
```json
{ "sdk": { "version": "10.0.404", "rollForward": "latestPatch" } }
```

## Migrations

The EF Core tools are pinned as a local tool in `dotnet-tools.json` (committed). Restore them once with `dotnet tool restore`, then use `dotnet ef ...`:

- Restore local tools: `dotnet tool restore`
- Create a migration: `dotnet ef migrations add <Name> --context BrandNest.Data.AppDbContext --output-dir Data/Migrations`
- Apply migrations: `dotnet ef database update --context BrandNest.Data.AppDbContext`
- The initial migration is `InitialCreate` and is already applied to the development database.

The `DbSeeder` runs automatically in Development and creates roles, categories, demo users, brands, and influencer profiles.

## Features Implemented

### R1: Brand Directory & Discovery
- **Directory** (`/BrandDirectory`, everyone incl. guests): category chips with brand counts, keyword search (brand name, description, page tagline), category filter, "verified only" filter, sorting (name A-Z, newest, verified first) and pagination (12 per page, out-of-range pages clamped). Filters are a GET form, so results can be bookmarked.
- **Brand cards** show logo (or initials), name, verified badge, category, tagline and a short description, and link to the brand page (R2).
- **Rating filter**: ratings belong to R6 (Ratings & Reviews, a teammate's feature). `BrandDirectoryService` documents where to add an average-rating column, rating sort and minimum-rating filter once R6 exists.
- No migration (uses `Brands`, `Categories` and R2's `BrandPages`).

### R2: Customizable Brand Identity Pages
- **My Brands** (`/BrandPage/Mine`, BrandOwner): the owner's brands hub with links to view and edit each brand's page.
- **Create Brand** (`/BrandPage/Create`, BrandOwner): name (unique, case-insensitive), category and short description. The brand starts unverified (verification only through R19) and gets an empty page in the same save.
- **Edit Page** (`/BrandPage/Edit/{id}`, owner only; others get 404): brand basics, tagline, about text, primary/secondary colours (`#RRGGBB`), logo and banner uploads, contact email/phone, website and social links (Facebook, Instagram, X, YouTube, TikTok; absolute http/https only).
- **Brand Page** (`/BrandPage/Details/{id}`, everyone incl. guests): a tabbed mini-site. The header uses the banner (or the primary colour) with readable text colour, logo (or initials), verified badge, tagline and category. Tabs: About and Contact; R3-R5 add Products, Collections, Campaigns and Events tabs. A Report link (R20) shows for signed-in users who don't own the brand.
- **Uploads**: JPG/PNG/WEBP only, max 2 MB, checked by extension, content type and file signature; saved as `wwwroot/uploads/brands/{brandId}/{guid}.ext` (git-ignored). A replaced or removed image is deleted only after the database save succeeds.
- **Migration**: `AddBrandPages` creates `BrandPages` (unique `BrandId`, cascade-deleted with its brand).

### R3: Brand Products & Collections
- **Manage** (`/Product/Manage/{brandId}`, owner only; others get 404): table of the brand's products, list of collections with product counts, and an inline "New collection" form.
- **Products** (`/Product/Create?brandId=`, `/Product/Edit/{id}`, `/Product/Delete/{id}` POST): name, description, price (0–1,000,000, USD), optional collection (must belong to the same brand), availability, image (same upload rules as R2). Max 500 products per brand. Deleting a product also deletes its image.
- **Collections** (`/Product/CreateCollection` POST, `/Product/EditCollection/{id}`, `/Product/DeleteCollection/{id}` POST): names unique within a brand (case-insensitive), max 50 per brand. Deleting a collection keeps its products (`CollectionId` becomes null; the FK is `ON DELETE SET NULL`).
- **Public**: brand page **Products** tab (grouped by collection, then "Other products") and **Collections** tab; product page (`/Product/Details/{id}`) with "More from this collection"; **Explore Products** (`/Product/Browse`) across brands by brand category, keyword (product or brand name), price range, sorting (newest, price, name) and paging.
- Display only: no cart or checkout (out of scope in the SRS).
- **Migration**: `AddProductsAndCollections` creates `Collections` and `Products`.

### R4: Brand Campaigns & Promotions
- **Manage** (`/Campaign/Manage/{brandId}`, owner only; others get 404): the brand's campaigns with type, status, dates and promotion count.
- **Campaign** fields: title, type (Launch, Seasonal, Discount, Awareness), goal, description, start/end dates (max one year). Field names follow the class diagram (`Id, BrandId, Title, Type, Status, Goal`) so R8, R10 and R11 can link to campaigns.
- **Promotions** (inside a campaign): title, optional code (3–30 letters/digits/dashes, stored upper-case, unique within the brand), optional discount (1–90%), description, valid dates inside the campaign's dates. Max 10 per campaign.
- **Members and guests**: `/Campaign` lists Active campaigns that have not ended (running first, then upcoming), filterable by type, category and keyword; the brand page **Campaigns** tab shows current and past (completed) campaigns. Expired promotions are hidden from members.
- **Visibility**: Active and Completed campaigns are public; Draft and Cancelled campaigns are owner-only (404 for others).
- **Concurrency**: a `ConcurrencyToken` is rotated on every change (edit, transition, promotion change); a mismatch returns "This campaign was changed by someone else. Please refresh and try again."
- **Migration**: `AddCampaigns` creates `Campaigns` and `Promotions`.

| Action | Who | From status | To status | Extra rule |
|---|---|---|---|---|
| Create | Brand owner | — | Draft | end ≥ start |
| Edit / change promotions | Brand owner | Draft, Active | (same) | promotions must still fit the dates |
| Launch | Brand owner | Draft | Active | end date is today or later |
| Complete | Brand owner | Active | Completed (final) | |
| Cancel | Brand owner | Draft, Active | Cancelled (final) | |
| Delete | Brand owner | Draft | (removed) | campaigns that ran are kept for R8/R10 |

### R5: Brand Event & Announcement Management
- **Manage** (`/Event/Manage/{brandId}`, owner only; others get 404): upcoming and scheduled events, then past events.
- **Event** fields: title, type (Launch, Sale, Announcement, Other; an announcement is an event of type Announcement), description, start, optional end (≥ start, max 90 days), optional location, optional **Publish at**. The entity is `BrandEvent` (table `Events`) because `event` is a C# keyword.
- **Scheduling**: an event whose Publish at is in the future is hidden from everyone except the owner (timeline, calendar, lists and details page all return 404 / omit it) until that time. The publish time must be before the event ends.
- **Cancel** keeps the event on the timeline with a "Cancelled" badge (it can no longer be edited and is left out of the upcoming list); **Delete** removes it.
- **Public**: brand page **Events** tab (activity timeline: upcoming grouped by month, then the 10 most recent past events); **Calendar** (`/Event/Calendar?year=&month=&brandId=`), a Monday-first month grid where multi-day events appear on each day, with previous/next/today links and all-brands or one-brand views; **Upcoming Events** (`/Event`) across brands, filterable by type and category.
- Times are site (server) local time.
- **Migration**: `AddBrandEvents` creates `Events`.

### R12: Influencer Discovery & Matching
- **Influencer Directory** (`/InfluencerMatch`): Filterable, searchable, paginated list of influencer profiles with keyword, category, location, audience size, and budget filters. Sorting by audience, budget, name, or newest.
- **Influencer Details** (`/InfluencerMatch/Details/{id}`): Full profile view with bio, audience info, budget range, and availability.
- **Brand Match** (`/InfluencerMatch/Match`): BrandOwners select one of their brands and optional filters (budget override, location, minimum audience) to get ranked influencer matches with a 0-100 score and detailed breakdown (Category 40%, Budget 30%, Audience 20%, Location 10%).
- **My Profile** (`/InfluencerMatch/MyProfile`): Influencers edit their own profile (category, audience, location, budget min/max, bio, availability).
- **Find Brands** (`/InfluencerMatch/FindBrands`): Influencers see verified brands in their content category, with budget overlap indicators.
- **Role-based access**: Directory/Details for all logged-in users; Match for BrandOwners only; MyProfile/FindBrands for Influencers only.
- **Migration**: `AddInfluencerMatching` adds `BudgetMin`, `BudgetMax`, `Bio`, `IsAvailable` to `InfluencerProfile` and `CollaborationBudget` to `Brand`.

### R13: Collaboration Proposal & Negotiation Workflow
- **Create Proposal** (`/Proposal/Create`): BrandOwners send a proposal to an influencer (brand dropdown limited to their own brands, title, requirements, deliverables, budget, deadline). Server validates ownership, influencer availability, budget > 0, future deadline, and only one open proposal per brand+influencer pair.
- **My Proposals** (`/Proposal/Mine`): Both BrandOwners and Influencers see proposals they are part of, filterable by status (Pending, Negotiating, Accepted, Rejected, Withdrawn) with status badges and an empty state.
- **Negotiation** (`/Proposal/Details/{id}`): Full timeline (Created, Message, CounterOffer, Accept, Reject, Withdraw) plus current terms. Only the actions available to the current user are shown, each as a POST form with anti-forgery.
- **Status rules**: Pending → Negotiating on a counter-offer; counter-offers are turn-based (only the party who did NOT make the latest offer may counter); Pending/Negotiating → Accepted only by the party who did NOT make the latest offer; Rejected by the influencer only; Withdrawn by the brand owner only; Accepted/Rejected/Withdrawn are final. Messages are allowed for both parties while open.

| State | Counter | Message | Accept | Reject | Withdraw |
|---|---|---|---|---|---|
| Pending | party who did NOT make last offer | either | party who did NOT make last offer | influencer | brand owner |
| Negotiating | party who did NOT make last offer | either | party who did NOT make last offer | influencer | brand owner |
| Accepted / Rejected / Withdrawn | — (final) | — | — | — | — |
- **Concurrency**: a `ConcurrencyToken` is rotated on every transition so two users cannot transition the same proposal at once.
- **Notifications**: every transition notifies the other party via `INotificationService`.
- **R14 hook**: `OnProposalAcceptedAsync` creates the Collaboration and its Deliverables (R14); in R13 it only set the status and notified.
- **Migration**: `AddCollaborationProposal` creates `CollaborationProposals` and `ProposalNegotiationEntries`.

### R14: Collaboration Progress & Campaign Tracking
- **Auto-creation**: accepting a proposal creates a `Collaboration` (same DB transaction) with `Deliverable`s split from the proposal's ContentDeliverables on new lines, `;` and `,` (trimmed, empty dropped, max 20, truncated to 200). Existing Accepted proposals are backfilled idempotently at startup (activity logged, no notification).
- **My Collaborations** (`/Collaboration/Mine`): both parties see their collaborations, filterable by stage, with a progress bar (approved ÷ total), deadline and overdue badge.
- **Tracker** (`/Collaboration/Details/{id}`): stage badge, progress, deliverables (status, submission URL/notes, review feedback) and an activity timeline. Only the actions available to the current user are rendered, each a POST form with anti-forgery.
- **Stage flow**: `Accepted(0)` → `ContentSubmitted(1)` → `UnderReview(2)` → `Completed(3)`. A requested revision returns the collaboration to `Accepted(0)` so the influencer can resubmit. `Completed` is final.

| Action | Who | When |
|---|---|---|
| Submit deliverable (URL + notes) | Influencer | stage ≠ Completed and deliverable Pending/RevisionRequested |
| Submit for review | Influencer | stage = Accepted and every deliverable Submitted/Approved |
| Start review | Brand owner | stage = ContentSubmitted |
| Approve deliverable | Brand owner | stage = UnderReview and deliverable Submitted |
| Request revision (feedback required) | Brand owner | stage = UnderReview and deliverable Submitted |
| Complete | Brand owner | stage = UnderReview and every deliverable Approved |
| Add deliverable | Brand owner | stage ≠ Completed |
- **Concurrency**: a `ConcurrencyToken` is rotated on every change; a mismatch (or a stale save) returns "Please refresh and try again."
- **Notifications**: every change notifies the other party via `INotificationService`.
- **Migration**: `AddCollaborationTracking` creates `Collaborations`, `Deliverables` and `CollaborationActivities`.

### R19: Brand Verification
- **Submission** (`/Verification/Submit`, BrandOwner): a brand owner submits an unverified brand they own that has no open request. Business name is required; documents description is required (≥ 20 chars); up to 5 document links, each an absolute `http`/`https` URL (one per line). A brand that is already verified, not owned, or has an open request is refused with a clear message.
- **My Verifications** (`/Verification/Mine`, BrandOwner): lists the owner's requests with status badges and a link to each request's details.
- **Review queue** (`/Verification/Queue`, Admin): paginated list of requests awaiting review, with a pending count.
- **Details** (`/Verification/Details/{id}`): owner and admin only (others get 404 / AccessDenied). Shows business info, documents, status, reviewer note and the append-only event history. Only the actions available to the current user are rendered (each a POST form with anti-forgery).
- **Status flow**: `Pending(0)` → `NeedsMoreInfo(1)` (admin requests more info, note required) → resubmit → `Pending(0)`; or `Pending(0)` → `Approved(2)` (brand becomes verified) / `Rejected(3)` (reason required). `Approved`/`Rejected` are final.
- **Verified badge**: a `_VerifiedBadge` partial renders a "Verified" badge on the brand owner's Find Brands and Match Results pages for verified brands.
- **Concurrency**: a `ConcurrencyToken` is rotated on every change; a mismatch returns "Please refresh and try again."
- **Notifications**: the owner is notified on decisions/info requests; admins are notified on submission/resubmission.
- **Migration**: `AddBrandVerification` creates `VerificationRequests` and `VerificationEvents` (append-only history).

### R20: Complaint & Moderation
- **Submission** (`/Complaint/Submit`, BrandOwner/Member/Influencer): a logged-in non-admin user reports a brand (fake brand, misleading information, inappropriate content, other). The brand must exist; a BrandOwner cannot report their own brand; reason required; description required (≥ 20 chars); one open complaint per reporter per brand. Admin cannot submit.
- **My Complaints** (`/Complaint/Mine`, non-Admin): lists the reporter's complaints with status badges and a "Report a brand" button.
- **Complaint Queue** (`/Complaint/Queue`, Admin): paginated list of complaints (open/investigating first), with status filter and open count badge.
- **Details** (`/Complaint/Details/{id}`): reporter or Admin only (brand owner gets 404, others 404/AccessDenied). Shows brand, reporter, reason, description, status, action, admin note, handler, timestamps, and append-only event history. Only the actions available to the current user are rendered (POST forms with anti-forgery).
- **Admin actions**: StartInvestigation (Open → UnderInvestigation, optional note); Resolve (Open/UnderInvestigation → Resolved, note required, action: None / BrandOwnerWarned / BrandVerificationRevoked); Dismiss (Open/UnderInvestigation → Dismissed, note required). Resolved/Dismissed are final.
- **BrandVerificationRevoked** sets `Brand.IsVerified = false` in the same SaveChanges (owner may submit a new verification request later).
- **Verified badge revoked**: a badge shows on the brand's Details page when verification is revoked.
- **Concurrency**: a `ConcurrencyToken` is rotated on every change; a mismatch returns "Please refresh and try again."
- **Notifications**: all Admins on new complaint; reporter on every status change; brand owner on Resolve with BrandOwnerWarned or BrandVerificationRevoked (reporter identity never revealed).
- **Report link**: a `_ReportBrandLink` partial renders a "Report" link on InfluencerMatch FindBrands and MatchResults pages (hidden for anonymous users).
- **Migration**: `AddComplaintModeration` creates `Complaints` and `ComplaintEvents` (append-only history).

| Action | Who | Allowed Status | Notes |
|---|---|---|---|
| Submit complaint | BrandOwner, Member, Influencer | — | brand exists, not own, no open by same reporter |
| Start Investigation | Admin | Open | optional note; sets UnderInvestigation |
| Resolve | Admin | Open, UnderInvestigation | note required; action: None / BrandOwnerWarned / BrandVerificationRevoked |
| Dismiss | Admin | Open, UnderInvestigation | note required; action stays None |
| View Details | Reporter, Admin | — | brand owner → 404; others → 404/AccessDenied |
| View Queue / Mine | Admin / non-Admin | — | — |

## Demo Accounts

| Email | Role | Password |
|---|---|---|
| admin@brandnest.test | Admin | Demo@12345 |
| owner1@brandnest.test | BrandOwner | Demo@12345 |
| owner2@brandnest.test | BrandOwner | Demo@12345 |
| member@brandnest.test | Member | Demo@12345 |
| inf1@brandnest.test | Influencer | Demo@12345 |
| inf2@brandnest.test | Influencer | Demo@12345 |
| inf3@brandnest.test | Influencer | Demo@12345 |

All passwords are development-only (`Demo@12345`).

## Folder Structure

```
BrandNest/                          # ASP.NET Core MVC project
  Controllers/                      # Thin controllers (Account, Home, InfluencerMatch, Proposal, Collaboration, Verification, Complaint, BrandPage, BrandDirectory, Product, Campaign, Event)
  Data/                             # AppDbContext, DbSeeder, Migrations, BrandContentSeeder (R2-R5 demo data)
  Models/                           # ApplicationUser, Category, Brand, InfluencerProfile, Notification, UserRole, CollaborationProposal, ProposalNegotiationEntry, ProposalStatus, ProposalEntryType, Collaboration, Deliverable, CollaborationActivity, CollaborationStage, DeliverableStatus, VerificationRequest, VerificationEvent, VerificationStatus, VerificationEventType, Complaint, ComplaintEvent, ComplaintTargetType, ComplaintReason, ComplaintStatus, ComplaintAction, ComplaintEventType, BrandPage, Collection, Product, Campaign, CampaignType, CampaignStatus, Promotion, BrandEvent, EventType
  Services/                         # INotificationService, NotificationService, IInfluencerMatchService, InfluencerMatchService, IProposalService, ProposalService, ICollaborationService, CollaborationService, IVerificationService, VerificationService, IComplaintService, ComplaintService, BrandAccess, IImageStorageService, ImageStorageService, IBrandPageService, BrandPageService, IBrandDirectoryService, BrandDirectoryService, IProductService, ProductService, ICampaignService, CampaignService, IEventService, EventService
  ViewModels/                       # RegisterViewModel, LoginViewModel, InfluencerFilterViewModel, InfluencerCardViewModel, InfluencerDetailsViewModel, MatchResultViewModel, InfluencerProfileEditViewModel, BrandMatchViewModel, PagedResult, MatchScoreBreakdown, ProposalCreateViewModel, ProposalCounterViewModel, ProposalMessageViewModel, ProposalListItemViewModel, ProposalDetailsViewModel, ProposalEntryViewModel, CollaborationListItemViewModel, CollaborationDetailsViewModel, DeliverableViewModel, ActivityViewModel, SubmitDeliverableViewModel, RequestRevisionViewModel, AddDeliverableViewModel, VerificationSubmitViewModel, VerificationResubmitViewModel, VerificationListItemViewModel, VerificationDetailsViewModel, VerificationEventViewModel, VerificationRejectViewModel, VerificationRequestInfoViewModel, ComplaintSubmitViewModel, ComplaintSelectBrandViewModel, ComplaintListItemViewModel, ComplaintQueueItemViewModel, ComplaintDetailsViewModel, ComplaintEventViewModel, ComplaintStartInvestigationViewModel, ComplaintResolveViewModel, ComplaintDismissViewModel, BrandPageViewModels, BrandDirectoryViewModels, ProductViewModels, CampaignViewModels, EventViewModels (one file per feature)
  Views/                            # Razor views (Account, Home, Shared, InfluencerMatch, Proposal, Collaboration, Verification, Complaint, BrandPage, BrandDirectory, Product, Campaign, Event)
  wwwroot/                          # Static assets (uploads/brands/{brandId}/ for brand images, git-ignored)
  appsettings.json                  # Committed config (placeholder connection string)
  appsettings.Development.json      # Local config (real password, git-ignored)
  Program.cs                        # App entry point, DI, seeding
BrandNest.slnx                      # Solution file
global.json                         # .NET SDK pin (10.0.404)
.gitignore                          # Git ignore rules
docs/
  AI_USAGE_LOG.md                   # AI usage disclosure
  TESTING.md                        # Manual test cases
README.md                           # This file
```

## Git Branch Rules

- Never commit directly to `main` after the initial skeleton.
- For each feature: create branch `feature/<short-name>`, make small meaningful commits, then ask before merging.
- One EF Core migration per feature, named clearly (e.g. `AddCollaborationProposal`).
- Never edit or delete a migration that was already pushed.
- Do not touch files belonging to other teammates' features.

## AI Usage Disclosure

See `docs/AI_USAGE_LOG.md` for a log of how AI was used in this project.
