# Agent Context for BrandNest (CSE470 Software Engineering Project)

## Project Overview
- **Course**: CSE470 Software Engineering
- **Project Name**: BrandNest — a multi-brand identity, discovery, and engagement hub
- **Description**: Web platform where many brands each get a customizable brand page, run campaigns, collaborate with influencers, and collect feedback. Members discover, compare, follow, and review brands. Admins verify brands, handle complaints, and moderate content.
- **Team**: 4 students, each builds their own features individually. This agent builds ONLY the 5 features listed below.
- **Repository**: GitHub at https://github.com/dazzai-n/BrandNest (cloned at `C:\Users\This Pc\470\BrandNest`)

## Mandatory Tech Stack (Cannot Be Changed)
- **C# on ASP.NET Core MVC** (.NET 10 LTS, `net10.0`, SDK 10.0.404 pinned via `global.json`)
- **Razor views** (`.cshtml`), server-rendered, styled with **Bootstrap 5** (via CDN)
- **Entity Framework Core** as ORM, **MySQL** as database (provider: `MySql.EntityFrameworkCore` 10.0.x by Oracle, configured with `options.UseMySQL(connectionString)`)
- **ASP.NET Core Identity** for authentication and role-based authorization
- **Chart.js** for charts, only if a feature needs it
- **FORBIDDEN**: MERN stack, Django, Flask, FastAPI, or any non-.NET backend. No React/Angular/Vue as main frontend. No real payment processing. No external AI API unless approved.

## Architecture (Strict MVC)
- `Models/`: Entity classes
- `Data/`: `AppDbContext` and seed code
- `ViewModels/`: View models
- `Controllers/`: Thin controllers that validate input and call services
- `Services/`: Business logic (interface + implementation, registered in DI)
- `Views/`: Razor views, one folder per controller
- Controllers must NOT contain business logic or direct complex queries; put these in Services.
- Views must NOT contain business logic.
- Use `async`/`await` for all database calls.
- Use view models for forms, never bind entities directly.

## Security and Quality Rules
- Anti-forgery tokens on every POST form (`[ValidateAntiForgeryToken]`).
- `[Authorize(Roles = "...")]` on every protected action.
- Validate input on the server (data annotations) and show clear validation messages.
- Use EF Core only (no raw SQL string concatenation).
- Use Razor output encoding (never `Html.Raw` on user input).
- Never commit secrets. `appsettings.json` holds a placeholder connection string; real values go in `appsettings.Development.json` or user-secrets (git-ignored).
- Add clear XML or short comments on non-obvious logic (for viva explanation).

## User Roles
- `Admin`, `BrandOwner`, `Member`, `Influencer` (plus Guest = unauthenticated visitor).
- Roles are supporting functionality, not counted as features.
- **Guest is not an Identity role**. Identity roles are only Admin, BrandOwner, Member, Influencer.

## Core Entities (Shared by Whole Team — Follow Names Exactly)
- `ApplicationUser` (extends `IdentityUser`): `Name`, `Role` (enum `UserRole`: Admin, BrandOwner, Member, Influencer)
- `Category`: `Id`, `Name`
- `Brand`: `Id`, `Name`, `Description`, `IsVerified`, `CategoryId`, `OwnerId` (FK to `ApplicationUser`)
- `InfluencerProfile`: `Id`, `UserId`, `ContentCategory`, `AudienceSize`, `Location`, `BudgetRange`, `AudienceInfo`
- `Notification`: `Id`, `UserId`, `Message`, `IsRead`, `CreatedAt`
- Teammates will add other entities (`BrandPage`, `Product`, `Campaign`, `Review`, etc.). **Do NOT create their entities.**

## My 5 Features (Only Features This Agent Builds)
1. **R12 Influencer Discovery & Matching**: Influencer directory with profiles (category, audience size, budget, location); filtering and rule-based matching score so brand owners and influencers can find suitable partners. Controller: `InfluencerMatchController`.
2. **R13 Collaboration Proposal & Negotiation Workflow**: Brand owner creates a `CollaborationProposal` (brand, influencer, requirements, budget, deadline, status); influencer reviews, negotiates (counter-offer), accepts or rejects. Controller: `ProposalController`.
3. **R14 Collaboration Progress & Campaign Tracking**: Accepted proposal becomes a `Collaboration` with `Deliverables`; stages: Proposed, Negotiating, Accepted, Content Submitted, Under Review, Completed; deadlines shown to both parties. Controller: `CollaborationController`.
4. **R19 Brand Verification & Trust System**: Brand owner submits a `VerificationRequest` with business documents; admin approves, rejects, or requests more info; verified badge on brand; verification history. Controller: `VerificationController`.
5. **R20 Complaint & Moderation System**: Users report fake brands, misleading info, or inappropriate content with a `Complaint`; admin reviews and updates status/action. Controller: `ComplaintController`.

## Git Rules
- Never commit directly to `main` after the initial skeleton.
- For each task: create branch `feature/<short-name>`, make small meaningful commits with clear messages (e.g., "Add CollaborationProposal model and migration"), and tell the user when the branch is ready to merge.
- Keep one EF Core migration per feature, named clearly (e.g., `AddCollaborationProposal`). Never edit or delete a migration that was already pushed.
- Do not touch files that belong to other teammates' features.

## AI Usage Disclosure
- Keep a file `docs/AI_USAGE_LOG.md`. After each task, append one row: Feature/Task, AI tool used (you), how you were used (specific), so the user can disclose it honestly in their SRS.
- After each task, also give the user a short plain-language explanation of every file created or changed, so they can understand and defend it.

## How We Work
- The user gives one task at a time. Do only that task.
- At the end of each task: ensure the project builds with no errors, tell the user exactly how to run and test it, list the files created/changed, and stop. Ask before making any decision not covered here.

## Environment (Windows 10)
- Repo cloned at `C:\Users\This Pc\470\BrandNest` (path has a space — always quote paths).
- GitHub: https://github.com/dazzai-n/BrandNest
- Installed SDKs: 10.0.404 and 11.0.100. Use **.NET 10 LTS (`net10.0`) ONLY**. Create `global.json` at repo root pinning SDK to 10.0.404 with `rollForward: latestPatch`.
- MySQL 8.0 Community Server runs locally on port 3306. Database: `brandnest_db`. User: `root`. Password: **[see appsettings.Development.json]**. Put the real password only in `appsettings.Development.json` (git-ignored), never in `appsettings.json` or any committed file.
- Guest is not an Identity role. The Identity roles are only Admin, BrandOwner, Member, Influencer.

## Decided Package Choices (Already Verified)
- EF Core packages: latest stable 10.0.x (`Microsoft.EntityFrameworkCore`, `.Design`, `.Tools`, `Microsoft.AspNetCore.Identity.EntityFrameworkCore`).
- MySQL provider: **Oracle `MySql.EntityFrameworkCore`**, latest stable 10.0.x, configured with `options.UseMySQL(connectionString)` (capital letters in `UseMySQL` are correct for this provider). **NOT Pomelo**, because Pomelo's latest stable release only supports EF Core 9.
- Install packages with `dotnet add package ...`, then `dotnet restore` and `dotnet build`. If restore shows an EF Core version conflict, stop and show the exact message.
- Known risk: Identity tables on MySQL can fail with "key too long". If the first migration fails with that, set explicit max lengths (e.g., 191) on the indexed Identity string columns in `OnModelCreating` and explain the change.
- Do not use any web fetch tool. Everything needed is in this message.

## Prior Session State
A previous agent session may have stopped midway through Task 1. The repo may contain partial work.
- 5 local commits exist (NOT pushed to origin/main): project skeleton with `global.json` and `.gitignore`, core models, `AppDbContext`, `DbSeeder`, `INotificationService`/`NotificationService`, viewmodels, Account and Home controllers, Razor views, `Program.cs` with Identity, MySQL, DI, and seeding.
- Untracked: `Views/Home/Privacy.cshtml`, `Views/Shared/Error.cshtml`, `Views/Shared/_Layout.cshtml.css`, `Views/Shared/_ValidationScriptsPartial.cshtml`, `wwwroot/`, `docs/`
- `README.md` is modified (possibly incomplete). `docs/AI_USAGE_LOG.md` exists.
- **NO Migrations folder exists yet** (wait — actually it does exist now with `InitialCreate`), so the database has not been created/applied.
- `appsettings.Development.json` is correctly git-ignored.

## Permissions
- For Task 1 only: may make small commits and push the initial skeleton directly to `main`.
- For every later task: work on a feature branch and do not commit or push unless asked.

## Current Task: Finish Task 1 (Project Skeleton)
Steps (in order, report briefly after each):
1. Write `docs/AGENT_CONTEXT.md` first (this file).
2. Review existing code against project rules (strict MVC, ViewModels, anti-forgery, `[Authorize]`, async, no secrets in tracked files). List problems and fix them.
3. Run `dotnet build` and fix all errors and warnings that matter.
4. Search all tracked files and git history of the 5 local commits for the database password. If it appears anywhere, stop and tell the user before doing anything else.
5. Create the `InitialCreate` migration (`dotnet ef migrations add InitialCreate`) and apply it (`dotnet ef database update`) against `brandnest_db`. If "key too long" errors appear on Identity tables, set explicit max lengths (e.g., 191) in `OnModelCreating` and explain the change. If `dotnet ef` is missing, use the local tool from `dotnet-tools.json` (`dotnet tool restore`).
6. Run the app and verify: Register works, Login and Logout work, seeded demo users can log in, the navbar changes by role, the access-denied page works. Give the user the demo accounts and exact steps to test.
7. Finish `README.md` (description, tech stack, prerequisites, connection string setup, migration commands, demo accounts, folder structure, git branch rules). Make sure `docs/AI_USAGE_LOG.md` has the Task 1 row.
8. Commit the remaining files in small meaningful commits, then push everything to `main`. Push only after the build passes and step 4 is clean.
9. Explain every file in plain language, then stop and wait for Task 2.