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
- Create a migration: `dotnet ef migrations add <Name> --context BrandNest.Data.AppDbContext`
- Apply migrations: `dotnet ef database update --context BrandNest.Data.AppDbContext`
- The initial migration is `InitialCreate` and is already applied to the development database.

The `DbSeeder` runs automatically in Development and creates roles, categories, demo users, brands, and influencer profiles.

## Features Implemented

### R12: Influencer Discovery & Matching
- **Influencer Directory** (`/InfluencerMatch`): Filterable, searchable, paginated list of influencer profiles with keyword, category, location, audience size, and budget filters. Sorting by audience, budget, name, or newest.
- **Influencer Details** (`/InfluencerMatch/Details/{id}`): Full profile view with bio, audience info, budget range, and availability.
- **Brand Match** (`/InfluencerMatch/Match`): BrandOwners select one of their brands and optional filters (budget override, location, minimum audience) to get ranked influencer matches with a 0-100 score and detailed breakdown (Category 40%, Budget 30%, Audience 20%, Location 10%).
- **My Profile** (`/InfluencerMatch/MyProfile`): Influencers edit their own profile (category, audience, location, budget min/max, bio, availability).
- **Find Brands** (`/InfluencerMatch/FindBrands`): Influencers see verified brands in their content category, with budget overlap indicators.
- **Role-based access**: Directory/Details for all logged-in users; Match for BrandOwners only; MyProfile/FindBrands for Influencers only.
- **Migration**: `AddInfluencerMatching` adds `BudgetMin`, `BudgetMax`, `Bio`, `IsAvailable` to `InfluencerProfile` and `CollaborationBudget` to `Brand`.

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
  Controllers/                      # Thin controllers (Account, Home, InfluencerMatch)
  Data/                             # AppDbContext, DbSeeder, Migrations
  Models/                           # ApplicationUser, Category, Brand, InfluencerProfile, Notification, UserRole
  Services/                         # INotificationService, NotificationService, IInfluencerMatchService, InfluencerMatchService
  ViewModels/                       # RegisterViewModel, LoginViewModel, InfluencerFilterViewModel, InfluencerCardViewModel, InfluencerDetailsViewModel, MatchResultViewModel, InfluencerProfileEditViewModel, BrandMatchViewModel, PagedResult, MatchScoreBreakdown
  Views/                            # Razor views (Account, Home, Shared, InfluencerMatch)
  wwwroot/                          # Static assets (uploads/)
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
