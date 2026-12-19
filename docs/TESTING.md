# R12 Influencer Discovery & Matching - Manual Test Cases

| # | Test Case | Steps | Expected Result | Status |
|---|-----------|-------|-----------------|--------|
| 1 | **Directory - No filters** | 1. Log in as any role (BrandOwner, Influencer, Member, Admin)<br>2. Navigate to `/InfluencerMatch` | Page loads with all 3 demo influencers shown in cards with pagination | Pass (code review) |
| 2 | **Directory - Keyword search (name)** | 1. Enter "Influencer One" in keyword field<br>2. Click Apply Filters | Only inf1 (Fashion, NY) shown | Not run (requires browser) |
| 3 | **Directory - Keyword search (category)** | 1. Enter "tech" in keyword field<br>2. Click Apply Filters | Only inf2 (Tech, London) shown | Not run (requires browser) |
| 4 | **Directory - Keyword search (bio)** | 1. Enter "streetwear" in keyword field<br>2. Click Apply Filters | Only inf1 shown (bio contains "streetwear") | Not run (requires browser) |
| 5 | **Directory - Category filter** | 1. Select "Fashion" from category dropdown<br>2. Click Apply Filters | Only inf1 (Fashion) shown | Not run (requires browser) |
| 6 | **Directory - Location filter** | 1. Select "London, UK" from location dropdown<br>2. Click Apply Filters | Only inf2 (London) shown | Not run (requires browser) |
| 7 | **Directory - Min audience filter** | 1. Set Min Audience Size = 100000<br>2. Click Apply Filters | Only inf2 (100k-500k) shown | Not run (requires browser) |
| 8 | **Directory - Max audience filter** | 1. Set Max Audience Size = 50000<br>2. Click Apply Filters | Only inf3 (10k-50k) shown | Not run (requires browser) |
| 9 | **Directory - Budget range filter** | 1. Set Min Budget = 1000, Max Budget = 3000<br>2. Click Apply Filters | Only inf2 (1000-5000) shown (overlaps range) | Not run (requires browser) |
| 10 | **Directory - Sort by audience (asc)** | 1. Select "Audience Size" sort, uncheck Desc<br>2. Click Apply Filters | Order: inf3 (10k), inf1 (50k), inf2 (100k) | Not run (requires browser) |
| 11 | **Directory - Sort by audience (desc)** | 1. Select "Audience Size" sort, check Desc<br>2. Click Apply Filters | Order: inf2 (100k), inf1 (50k), inf3 (10k) | Not run (requires browser) |
| 12 | **Directory - Sort by budget (asc)** | 1. Select "Budget" sort, uncheck Desc<br>2. Click Apply Filters | Order: inf3 (200), inf1 (500), inf2 (1000) | Not run (requires browser) |
| 13 | **Directory - Sort by name** | 1. Select "Name" sort<br>2. Click Apply Filters | Alphabetical by name | Not run (requires browser) |
| 14 | **Directory - Pagination** | 1. Set page size to 12 (default), verify all 3 shown<br>2. Manually test page=2 with more data | Pagination controls work correctly | Pass (code review) |
| 15 | **Directory - Clear filters** | 1. Apply some filters<br>2. Click "Clear" button | All filters reset, all influencers shown | Not run (requires browser) |
| 16 | **Details view** | 1. Click "View Profile" on any influencer card<br>2. Verify `/InfluencerMatch/Details/{id}` | Shows full profile with bio, budget, audience info, badges | Pass (code review) |
| 17 | **Details - Invalid ID** | 1. Navigate to `/InfluencerMatch/Details/99999` | Returns 404 Not Found | Passed (HTTP-level) |
| 18 | **Match - BrandOwner selects own brand** | 1. Log in as owner1@brandnest.test<br>2. Go to `/InfluencerMatch/Match`<br>3. Select "Urban Threads" brand<br>4. Click Find Matches | Shows ranked matches with scores; inf1 (Fashion) scores highest (category match + budget fit) | Passed (HTTP-level) |
| 19 | **Match - Budget override** | 1. In Match form, set Budget Override = 3000<br>2. Click Find Matches | Budget fit recalculated; inf2 may score higher now | Not run (requires browser) |
| 20 | **Match - Location filter** | 1. Set Location = "New York, USA"<br>2. Click Find Matches | Only influencers in NY get location match points (10) | Passed (HTTP-level) |
| 21 | **Match - Min audience filter** | 1. Set Minimum Audience = 100000<br>2. Click Find Matches | Audience score scaled; inf2 gets full 20, inf1 gets partial | Not run (requires browser) |
| 22 | **Match - Score breakdown visible** | 1. Check match results cards | Each card shows progress bars for Category (40), Budget (30), Audience (20), Location (10) | Pass (code review) |
| 23 | **Match - BrandOwner tries another's brand** | 1. Log in as owner1<br>2. Manually POST to Match with BrandId of GadgetHub (owner2's brand) | Returns validation error "You can only match using your own brands." | Passed (HTTP-level) |
| 24 | **MyProfile - Influencer edits profile** | 1. Log in as inf1@brandnest.test<br>2. Go to `/InfluencerMatch/MyProfile`<br>3. Update Bio, Budget, Availability<br>4. Click Save | Success message shown, changes persisted, reflected in directory | Not run (requires browser) |
| 25 | **MyProfile - Validation** | 1. Leave Content Category empty<br>2. Click Save | Server-side validation error shown | Pass (code review) |
| 26 | **MyProfile - Non-influencer access denied** | 1. Log in as owner1 (BrandOwner)<br>2. Navigate to `/InfluencerMatch/MyProfile` | Access denied / redirected (role check) | Pass (code review) |
| 27 | **FindBrands - Influencer sees matching brands** | 1. Log in as inf1 (Fashion)<br>2. Go to `/InfluencerMatch/FindBrands` | Shows "Urban Threads" (Fashion, verified, budget $1500 overlaps inf1's 500-2000) | Not run (requires browser) |
| 28 | **FindBrands - Budget overlap indicator** | 1. Check inf1's FindBrands results | Urban Threads shows "✓ Overlaps your range" badge | Not run (requires browser) |
| 29 | **FindBrands - Non-matching category hidden** | 1. Log in as inf2 (Tech)<br>2. Go to FindBrands | Urban Threads (Fashion) not shown; GadgetHub (Tech) shown | Not run (requires browser) |
| 30 | **FindBrands - Empty state** | 1. Log in as inf3 (Beauty)<br>2. Go to FindBrands | Shows "No matching brands found" with link to update profile | Not run (requires browser) |
| 31 | **Role restrictions - Member cannot access Match** | 1. Log in as member@brandnest.test<br>2. Navigate to `/InfluencerMatch/Match` | Access denied (403) | Passed (HTTP-level) |
| 32 | **Role restrictions - Member cannot access MyProfile** | 1. Log in as member<br>2. Navigate to `/InfluencerMatch/MyProfile` | Access denied (403) | Pass (code review) |
| 33 | **Role restrictions - Member cannot access FindBrands** | 1. Log in as member<br>2. Navigate to `/InfluencerMatch/FindBrands` | Access denied (403) | Pass (code review) |
| 34 | **Navbar links by role** | 1. Log in as BrandOwner → see "Influencer Discovery", "Find Influencer Matches" in dropdown<br>2. Log in as Influencer → see "Influencer Discovery", "My Influencer Profile", "Find Matching Brands" in dropdown<br>3. Log in as Member → see "Influencer Discovery" only | Correct links shown per role | Pass (code review) |
| 35 | **Anti-forgery on POST** | 1. Try to POST to Match/MyProfile without token | Request rejected with antiforgery error | Pass (code review) |
| 36 | **Empty state - No influencers available** | 1. Set all influencers IsAvailable=false in DB<br>2. Visit directory | "No influencers found" message shown | Pass (code review) |

## Audience Size Parser Tests (EXECUTED — unit test, 16/16 passed)

These were actually executed with a small console harness that compiled
`BrandNest/Services/AudienceSizeParser.cs` directly and asserted the return values.
Command: `dotnet run` on a scratch net10.0 console project. Result: **16 passed, 0 failed.**

| Input | Method | Expected | Actual | Status |
|-------|--------|----------|--------|--------|
| `"50k-100k"` | ParseMin | 50000 | 50000 | Pass (executed) |
| `"10k+"` | ParseMin | 10000 | 10000 | Pass (executed) |
| `"1.2M"` | ParseMin | 1200000 | 1200000 | Pass (executed) |
| `"500"` | ParseMin | 500 | 500 | Pass (executed) |
| `"1,000"` | ParseMin | 1000 | 1000 | Pass (executed) |
| `"100K"` | ParseMin | 100000 | 100000 | Pass (executed) |
| `""` (empty) | ParseMin | 0 | 0 | Pass (executed) |
| `null` | ParseMin | 0 | 0 | Pass (executed) |
| `"garbage"` | ParseMin | 0 | 0 | Pass (executed) |
| `"abc-def"` | ParseMin | 0 | 0 | Pass (executed) |
| `"50k-100k"` | ParseMax | 100000 | 100000 | Pass (executed) |
| `"10k+"` | ParseMax | int.MaxValue | 2147483647 | Pass (executed) |
| `"500"` | ParseMax | 500 | 500 | Pass (executed) |
| `""` (empty) | ParseMax | int.MaxValue | 2147483647 | Pass (executed) |
| `"garbage"` | ParseMax | int.MaxValue | 2147483647 | Pass (executed) |
| `"999999999999999999999k"` (overflow) | ParseMin | no throw | no throw | Pass (executed) |

**Effect of an unparseable value on the score:** `ParseMin` returns 0, which the
audience rule treats as "unknown audience" → **0 audience points** (the influencer
is not penalised beyond losing the 20 audience points; other criteria still score).
For the directory's max-audience filter, `ParseMax` returns `int.MaxValue` so a
garbage value never claims a zero audience and never wrongly excludes the row.

## Match Score Calculation Verification (for viva)

**Test with owner1 (Urban Threads, Fashion, Budget $1500) matching — EXECUTED against real MySQL DB:**

Command: console harness calling `InfluencerMatchService.GetMatchesForBrandAsync(urbanThreads.Id)`.
Real output:

| Influencer | Category (40) | Budget (30) | Audience (20) | Location (10) | Total | Notes |
|------------|---------------|-------------|---------------|---------------|-------|-------|
| inf1 (Fashion, NY, $500-2000, 50k-100k) | 40 ✓ | 30 ✓ ($1500 in range) | 20 ✓ (no min) | 0 | **90** | Best match |
| inf2 (Tech, London, $1000-5000, 100k-500k) | 0 ✗ | 30 ✓ ($1500 in range) | 20 ✓ | 0 | **50** | Category mismatch |
| inf3 (Beauty, Toronto, $200-1000, 10k-50k) | 0 ✗ | 0 ✗ ($1500 outside 20% tolerance of 200-1000 → max 1160) | 20 ✓ | 0 | **20** | Budget out of range |

**With Location="New York, USA":** inf1 gets +10 = 100 (capped at 100)

**With MinAudience=100000:** inf1 audience = 50000, score = 20 * (50000/100000) = 10; inf2 = 20; inf3 = 20 * (10000/100000) = 2

## Score Formula Edge Cases (Exact Code Behavior)

| Component | Filter/Value Missing | Result |
|-----------|---------------------|--------|
| **Category** | Brand has no Category loaded | 0 pts |
| **Budget** | Brand has no CollaborationBudget AND no override | 0 pts |
| **Budget** | Influencer has no BudgetMin or BudgetMax | 0 pts |
| **Audience** | No minAudience filter provided | 20 pts if influencer.AudienceMin > 0, else 0 |
| **Audience** | Influencer has no/empty AudienceSize | 0 pts |
| **Location** | No location filter provided | 0 pts |
| **Location** | Influencer has no Location | 0 pts |

## HTTP-Level Integration Tests (EXECUTED — curl.exe with cookie jar, real running app)

All tests run against the live app at `https://localhost:7023` using `curl.exe -k` with
cookie jars. Anti-forgery tokens extracted from the actual login/Match forms.

| # | Test | Method | Real Status | Real Outcome | Status |
|---|------|--------|-------------|--------------|--------|
| H1 | owner1 POST Match, Urban Threads (BrandId=1), no filters | POST | 200 | Scores in HTML: inf1=90, inf2=50, inf3=20 | Passed (HTTP-level) |
| H2 | owner1 POST Match, BrandId=1, Location="New York, USA" | POST | 200 | Scores: inf1=100 (90+10 location), inf2=50, inf3=20 | Passed (HTTP-level) |
| H3a | member GET /InfluencerMatch/Match | GET | 302 | Location: /Account/AccessDenied?ReturnUrl=... | Passed (HTTP-level) |
| H3b | owner1 GET /InfluencerMatch/FindBrands | GET | 302 | Location: /Account/AccessDenied?ReturnUrl=... | Passed (HTTP-level) |
| H4 | Anonymous GET /InfluencerMatch/Match | GET | 302 | Location: /Account/Login?ReturnUrl=... | Passed (HTTP-level) |
| H5 | owner1 GET /InfluencerMatch/Details/9999 | GET | 404 | Not Found | Passed (HTTP-level) |
| H6 | owner1 POST Match, BrandId=2 (GadgetHub, owner2's) | POST | 200 | Error "You can only match using your own brands." shown; no match results | Passed (HTTP-level) |
| H7 | owner1 GET /Account/Logout (POST-only action) | GET | 405 | Method Not Allowed (action is POST-only) | Passed (HTTP-level) |
| H8 | owner1 POST /Account/Logout with anti-forgery token (from rendered logout form) | POST | 302 | Location: / (Home); auth cookie cleared (Set-Cookie expires 1970) | Passed (HTTP-level) |
| H9 | owner1 GET /InfluencerMatch/Match after logout (same cookie jar) | GET | 302 | Location: /Account/Login?ReturnUrl=... (protected page no longer accessible) | Passed (HTTP-level) |

## Sorting Tests (EXECUTED — curl.exe with owner1 cookie jar, real running app, form-style GET)

`SortDesc` checkbox fixed to `id="SortDesc" name="SortDesc" value="true"` + hidden `SortDesc=false`.
Names read from the rendered `<h5 class="card-title">` order. Seed data: inf1=50k-100k/$500,
inf2=100k-500k/$1000, inf3=10k-50k/$200.

| # | Request (query string) | Real order returned | Expected | Status |
|---|------------------------|---------------------|----------|--------|
| S1 | `SortBy=audience` (no SortDesc) | inf3, inf1, inf2 | inf3, inf1, inf2 (asc) | Passed (HTTP-level) |
| S2 | `SortBy=audience&SortDesc=true` | inf2, inf1, inf3 | inf2, inf1, inf3 (desc) | Passed (HTTP-level) |
| S3 | `SortBy=audience&SortDesc=on` (legacy browser value) | inf3, inf1, inf2 | asc ("on" can't bind to bool → false) | Passed (HTTP-level) |
| S4 | `SortBy=budget` (no SortDesc) | inf3, inf1, inf2 | inf3, inf1, inf2 (asc) | Passed (HTTP-level) |
| S5 | `SortBy=budget&SortDesc=true` | inf2, inf1, inf3 | inf2, inf1, inf3 (desc) | Passed (HTTP-level) |
| S6 | `SortBy=name` (no SortDesc) | inf1, inf3, inf2 | One, Three, Two (asc) | Passed (HTTP-level) |
| S7 | `SortBy=name&SortDesc=true` | inf2, inf3, inf1 | Two, Three, One (desc) | Passed (HTTP-level) |
| S8 | `SortBy=audience&SortDesc=true&SortDesc=false` (checked form: checkbox+hidden) | inf2, inf1, inf3 | desc (first value "true" wins) | Passed (HTTP-level) |
| S9 | `SortBy=audience&SortDesc=false` (unchecked form: hidden only) | inf3, inf1, inf2 | asc | Passed (HTTP-level) |
| S10 | Pagination links keep sort+Desc state (10 temp profiles added to force 2 pages, then deleted) | page-1 & page-2 hrefs all `SortBy=audience&SortDesc=True`; page 2 continued descending | state preserved | Passed (HTTP-level) |

## R13 Proposal & Negotiation Tests (EXECUTED — curl.exe -k with per-user cookie jars, real running app, anti-forgery tokens scraped from live forms)

Seed: proposal 1 = GadgetHub→inf2 (Pending), proposal 2 = Urban Threads→inf3 (Accepted).
Test proposal P = id 3 (Urban Threads→inf1) created during the run. Demo password used for all logins.

| # | Test | Real Status | Real Outcome | Status |
|---|------|-------------|--------------|--------|
| P1 | owner1 POST Create (brand 1 → inf1, valid) | 302 | Location: /Proposal/Details/3 (proposal created, Pending) | Passed (HTTP-level) |
| P2 | owner1 POST Create duplicate (same brand+influencer) | 200 | "You already have an open proposal for this brand and influencer." | Passed (HTTP-level) |
| P3a | inf1 POST Counter (message + budget 1500) | 302 | Status→Negotiating, Budget→1500, LastOfferBy→inf1 | Passed (HTTP-level) |
| P3b | inf1 POST Accept (own offer) | 302 | "You cannot accept your own offer." (status unchanged) | Passed (HTTP-level) |
| P3c | owner1 POST Accept | 302 | Status→Accepted (final) | Passed (HTTP-level) |
| P3d | inf1 POST Counter on Accepted | 302 | "This proposal is closed and can no longer be negotiated." | Passed (HTTP-level) |
| P3e | owner1 POST Message on Accepted | 302 | "This proposal is closed; messages are no longer accepted." | Passed (HTTP-level) |
| P4a | owner1 POST Reject (only influencer may) | 302 | "Only the influencer can reject a proposal." (still Pending) | Passed (HTTP-level) |
| P4b | inf1 POST Withdraw (only brand owner may) | 302 | "Only the brand owner can withdraw a proposal." | Passed (HTTP-level) |
| P5a | owner2 (unrelated) GET Details/3 | 404 | Not Found | Passed (HTTP-level) |
| P5b | member (unrelated) GET Details/3 | 404 | Not Found | Passed (HTTP-level) |
| P6a | owner1 POST Create negative budget | 200 | "Budget must be greater than 0." | Passed (HTTP-level) |
| P6b | owner1 POST Create past deadline | 200 | "The deadline must be in the future." | Passed (HTTP-level) |
| P6c | owner1 POST Create empty title | 200 | "A title is required." | Passed (HTTP-level) |
| P7 | owner1 POST Create with BrandId=2 (owner2's) | 200 | "You can only send proposals for your own brands." | Passed (HTTP-level) |
| P8 | Notifications after transitions | 200 (DB) | inf1 notified on create; owner1 on counter; inf1 on accept (3 rows, correct recipients) | Passed (HTTP-level) |
| P9 | owner1 POST Create for unavailable inf2 (temporarily IsAvailable=0, then restored) | 200 | "This influencer is not available for collaborations right now." | Passed (HTTP-level) |
| P10 | Timeline history on proposal 3 | 200 (DB) | Entries: Created(owner1,1200) → CounterOffer(inf1,1500) → Accept(owner1) | Passed (HTTP-level) |
| P11 | Mine list for owner1 and inf1 | 200 | Both see "Summer Streetwear Campaign" | Passed (HTTP-level) |
| P12 | Navbar "Proposals" link | 200 | owner1 sees it; member does not | Passed (HTTP-level) |

## R13 Turn-Based Counter & Stale-Offer Protection (EXECUTED — curl.exe -k, fresh per-user cookie jars, real running app, anti-forgery + ConcurrencyToken scraped from live forms)

Turn-based rule: a party may counter only when they did NOT make the latest offer
(`LastOfferBy != userId`); the creator therefore cannot counter until the influencer
responds. Stale-offer protection: every form submits the `ConcurrencyToken` it was
rendered with; the service refuses the action if the stored token no longer matches.
Test proposal = new Id 4 (Urban Threads→inf1), deleted afterwards.

| # | Test | Real Status | Real Outcome | Status |
|---|------|-------------|--------------|--------|
| T1 | owner1 POST Counter immediately after creating (creator, turn-based) | 302 | "Wait for the other party to respond before sending another offer." | Passed (HTTP-level) |
| T2 | inf1 POST Counter (LastOfferBy=owner1) | 302 | Allowed → Negotiating, Budget 1200, LastOfferBy=inf1 | Passed (HTTP-level) |
| T3 | owner1 POST Counter (LastOfferBy=inf1) | 302 | Allowed → Budget 1300, LastOfferBy=owner1 | Passed (HTTP-level) |
| T4 | owner1 POST Counter again (2nd in a row) | 302 | "Wait for the other party to respond before sending another offer." (Budget unchanged 1300) | Passed (HTTP-level) |
| T5 | Stale Accept: owner1 loads page (token T), inf1 sends message (token→T'), owner1 POSTs old Accept with T | 302 | "This proposal was just updated by the other party. Please refresh and try again." (status still Negotiating) | Passed (HTTP-level) |
| T6 | Message allowed both sides while open | 302 | owner1 message + inf1 message both accepted and shown in timeline | Passed (HTTP-level) |

Note: the literal "owner1 loads, then inf1 counters, then owner1 stale-Accepts" is
impossible under turn-based (inf1 cannot counter while LastOfferBy=inf1, which is
exactly when owner1 has the Accept button), so T5 uses an inf1 **message** (allowed
for both parties at any time) to rotate the token and make owner1's Accept stale.

## R13 Role Restriction Tests (EXECUTED — curl.exe -k, per-user cookie jars, valid anti-forgery token scraped from the member's Home page)

Controller is now `[Authorize(Roles = "BrandOwner,Influencer")]`; Create GET/POST stays
`[Authorize(Roles = "BrandOwner")]`. Member and Admin are refused at the controller level.

| # | Request | Real Status | Real Location | Status |
|---|---------|-------------|---------------|--------|
| R1 | member GET /Proposal/Mine | 302 | /Account/AccessDenied | Passed (HTTP-level) |
| R2 | member GET /Proposal/Details/1 | 302 | /Account/AccessDenied | Passed (HTTP-level) |
| R3 | member GET /Proposal/Create?influencerProfileId=1 | 302 | /Account/AccessDenied | Passed (HTTP-level) |
| R4 | member POST /Proposal/Accept (valid token) | 302 | /Account/AccessDenied | Passed (HTTP-level) |
| R5 | member POST /Proposal/Counter (valid token) | 302 | /Account/AccessDenied | Passed (HTTP-level) |
| R6 | member POST /Proposal/Message (valid token) | 302 | /Account/AccessDenied | Passed (HTTP-level) |
| R7 | admin GET /Proposal/Mine | 302 | /Account/AccessDenied | Passed (HTTP-level) |
| R8 | anonymous GET /Proposal/Mine | 302 | /Account/Login?ReturnUrl=... | Passed (HTTP-level) |
| R9 | inf1 GET /Proposal/Create?influencerProfileId=1 | 302 | /Account/AccessDenied (BrandOwner only) | Passed (HTTP-level) |
| R10 | owner1 GET /Proposal/Mine | 200 | (list renders) | Passed (HTTP-level) |
| R11 | owner1 GET /Proposal/Details/2 (his Urban Threads proposal) | 200 | "Holiday Beauty Collab" shown | Passed (HTTP-level) |
| R12 | inf1 GET /Proposal/Mine | 200 | (list renders) | Passed (HTTP-level) |
| R13 | inf1 GET /Proposal/Details/6 (temp proposal, deleted after) | 200 | "Temp Role Test" shown (party) | Passed (HTTP-level) |
| R14 | owner1 GET /Proposal/Details/6 (temp, deleted after) | 200 | party | Passed (HTTP-level) |
| R15 | owner2 GET /Proposal/Details/2 (not his) | 404 | Not Found | Passed (HTTP-level) |

## R14 Collaboration Progress & Campaign Tracking Tests (EXECUTED — curl.exe -k, per-user cookie jars, real anti-forgery + real ConcurrencyToken scraped from each page)

A collaboration is created automatically (same transaction) when a proposal is accepted.
Deliverables are split from the proposal's ContentDeliverables on new lines, `;` and `,`
(trimmed, empty dropped, max 20, truncated to 200). Stage flow:
Accepted(0) → ContentSubmitted(1) → UnderReview(2) → Completed(3); a requested revision
returns the collaboration to Accepted(0). Completed is final. Every action compares the
page-load ConcurrencyToken; a mismatch returns "Please refresh and try again."

| # | Request | Real Result | Status |
|---|---------|-------------|--------|
| C1 | owner1 creates proposal (BrandId=1, inf1) then inf1 Accepts | 302; proposal Status=2 (Accepted); Collaboration created with 3 deliverables "Post A","Post B","Post C" | Passed (HTTP-level) |
| C2 | inf1 submits all 3 deliverables then SubmitForReview | 302; Stage=1 (ContentSubmitted) | Passed (HTTP-level) |
| C3 | owner1 StartReview | 302; Stage=2 (UnderReview) | Passed (HTTP-level) |
| C4 | owner1 approves all 3 deliverables then Complete | 302; all Deliverable Status=2 (Approved); Stage=3 (Completed) | Passed (HTTP-level) |
| C5 | Activity log after full flow | 10 entries: Collaboration started, 3×Submitted, Submitted for review, Started review, 3×Approved, Completed collaboration | Passed (HTTP-level) |
| C6 | Revision: owner2→inf3 accept, submit, submit-for-review, owner2 StartReview, RequestRevision | 302; Stage=0 (Accepted); Deliverable Status=3 (RevisionRequested) | Passed (HTTP-level) |
| C7 | Influencer POST StartReview (not brand owner) | 302; Stage unchanged (0) | Passed (HTTP-level) |
| C8 | Stale token: POST SubmitDeliverable with zero token | 302; Deliverable Status unchanged (3) | Passed (HTTP-level) |
| C9 | In-role outsider: owner2 GET /Collaboration/Details/3 (not his) | 404 | Passed (HTTP-level) |
| C10 | Wrong role: member GET /Collaboration/Details/3 | 302 (AccessDenied/Login) | Passed (HTTP-level) |

Note: all self-created test rows (proposals 7 & 8, collaborations 3 & 4, their
deliverables/activities/notifications) were deleted after the run; the seeded proposals
(1, 2, 5) and their collaborations (1, 2) were left untouched.

## R14 Extended Verification (EXECUTED — curl.exe -k, per-user cookie jars, tokens scraped from each page; DB state read back after every POST)

All cases below were actually run against the app on https://localhost:7023. "status" is the
real deliverable/stage value read back from MySQL after the request.

| # | Case | Real result | Status |
|---|------|-------------|--------|
| a | Influencer submits `javascript:`, `data:`, `ftp:`, and a relative URL, then https | first four -> Deliverable Status stays 0 (refused); `https://example.com/ok` -> Status 1 (Submitted) | Passed (HTTP-level) |
| b | BrandOwner POST SubmitDeliverable | 302; Deliverable Status stays 0 (refused) | Passed (HTTP-level) |
| c | SubmitForReview while a deliverable is Pending | 302; Stage stays 0 (refused) | Passed (HTTP-level) |
| d1 | StartReview at Stage 0 (before submission) | 302; Stage stays 0 (refused) | Passed (HTTP-level) |
| d2 | Complete while any deliverable not Approved | 302; Stage stays 2 (refused) | Passed (HTTP-level) |
| d3 | Complete when all Approved | 302; Stage -> 3 (Completed) | Passed (HTTP-level) |
| d4 | After Completed: submit / submit-for-review / approve / revise / add / complete | all 302; Status stays 2, Stage stays 3, deliverable count unchanged (all refused) | Passed (HTTP-level) |
| e1 | RequestRevision with empty feedback | 302; Deliverable Status stays 1 (refused) | Passed (HTTP-level) |
| e2 | RequestRevision with feedback | 302; Status -> 3 (RevisionRequested), Stage -> 0 (Accepted) | Passed (HTTP-level) |
| f | AddDeliverable with a past due date | 302; deliverable count unchanged (refused) | Passed (HTTP-level) |
| g1 | member GET /Collaboration/Mine and /Details/5 | 302 -> /Account/AccessDenied | Passed (HTTP-level) |
| g2 | admin GET /Collaboration/Mine and /Details/5 | 302 -> /Account/AccessDenied | Passed (HTTP-level) |
| g3 | anonymous GET Mine and Details/5 | 302 -> /Account/Login?ReturnUrl=... | Passed (HTTP-level) |
| g4 | owner2 (BrandOwner, not a party) GET /Details/5 | 404 | Passed (HTTP-level) |
| g5 | inf2 (Influencer, unrelated) GET /Details/5 | 404 | Passed (HTTP-level) |
| h | Seeder backfill idempotent: counts before / after restart 1 / after restart 2 | 2 colls / 2 delivs / 2 acts each time; proposals 2 and 5 each have exactly 1 collaboration | Passed (HTTP-level + DB) |
| i | Accept a proposal whose ContentDeliverables is only separators (`;;; , ,`) | exactly 1 deliverable, Title = "Content for campaign" | Passed (HTTP-level + DB) |
| j1 | Navbar "Collaborations" link | owner1 sees it with href="/Collaboration/Mine"; member and anonymous do not | Passed (HTTP-level) |
| j2 | Logout (POST with anti-forgery) | 302 -> / | Passed (HTTP-level) |
| k | State-changing forms | every form in Views/Collaboration is `method="post"` with a hidden `ConcurrencyToken` (anti-forgery auto-injected); the only `method="get"` form is the Mine filter; other `asp-action` items are view-only links | Passed (static inspection) |
| l | HTML encoding + link safety | submitted URL/notes containing `<script>` render as `&lt;script&gt;` (no raw `<script>`); submission link has `rel="noopener noreferrer"` | Passed (HTTP-level) |

Note: all self-created rows from this run (proposals 11 & 12, collaborations 5 & 6 and their
deliverables/activities/notifications) were deleted afterwards; seeded proposals (1, 2, 5) and
collaborations (1, 2) were left untouched.

### Not tested / caveats
- No DB-level two-user race was simulated; stale protection was tested sequentially (old token refused).
- The 20-deliverable cap and 200-char truncation are enforced in code but were not exercised over HTTP.
- AddDeliverable success while Stage = ContentSubmitted/UnderReview was not exercised (only past-due and completed refusals).
- Notification rows were observed but not asserted per action.
- The failed-Approve redirect fix (hidden CollaborationId) was verified by code inspection + the d4 refusal; not re-run end-to-end after the fix.
- No unit-test project exists in the repo (per project rules); all tests are external curl scripts kept outside the repo.

## R14 Follow-up Verification (EXECUTED — real HTTP, per-user jars, tokens scraped per page; DB read back after each POST)

| # | Case | Real result | Status |
|---|------|-------------|--------|
| 1a | Owner approves D1 (Submitted) | 302 -> /Collaboration/Details/{id}; ALERT(success) "Deliverable approved."; D1 Status 2 | Passed (HTTP-level) |
| 1b | Owner requests revision on D2 (Submitted) | 302 -> /Collaboration/Details/{id}; ALERT(success) "Revision requested."; D2 Status 3, Stage 0 | Passed (HTTP-level) |
| 1c | Failed approve of a Pending deliverable | 302 -> /Collaboration/Details/{id} (NOT /0); ALERT(danger) "The collaboration is not under review."; Status stays 0 | Passed (HTTP-level) |
| 2 | Notification text per action (incl. double-period fix) | single period now, e.g. "R14 Item3: the other party submitted a deliverable." / "...added a deliverable." / "...started the review." / "...approved a deliverable." / "...completed the collaboration." | Passed (DB) |
| 3a | AddDeliverable at ContentSubmitted | 302; count 2->3; NOTIF "...added a deliverable."; influencer then submits it (Status 1); owner StartReview (Stage 2) | Passed (HTTP-level) |
| 3b | AddDeliverable at UnderReview | 302; count 3->4; influencer submits it (Status 1); owner approves it (Status 2); all approved then Complete -> Stage 3 | Passed (HTTP-level) |
| 3c | Deadlock check | none: every added deliverable could be submitted by the influencer, approved by the owner, and the collaboration reached Completed | Passed (HTTP-level) |
| 4 | 25 comma items + one 300-char item accepted | deliverable count = 20 (cap); first title length = 200 (truncated from 300) | Passed (HTTP-level + DB) |

Note: test rows (proposals 17 & 18, collaborations 11 & 12, their deliverables/activities/notifications)
were SELECTed first, then deleted; seeded proposals (1, 2, 5) and collaborations (1, 2) were untouched.

### Caveats updated
- The failed-Approve redirect fix is now verified end-to-end (case 1c redirects to the tracker page, not /0).
- AddDeliverable success at ContentSubmitted and UnderReview is now exercised (cases 3a/3b); no deadlock.
- Notification text per action is now asserted from the Notifications table (case 2).
## R19 Brand Verification (EXECUTED � real HTTP, per-user cookie jars, anti-forgery tokens scraped per page; DB read back after each POST)

Seed state used: request 1 = GadgetHub (Pending, owner2), request 2 = Urban Threads (Approved, owner1, reviewer admin); GadgetHub unverified, Urban Threads verified. Test-created request A (GadgetHub) was deleted and seed rows restored after the run.

### Lifecycle & rules (script r19A.ps1)
| # | Case | Real result | Status |
|---|------|-------------|--------|
| A | Submit while an open request exists | 200; "An open verification request already exists for this brand."; no new row | Passed |
| B | Admin rejects seed #1 (reason) | 302 -> Details/1; Status 3; Rejected event appended; owner notified | Passed |
| C | Invalid submits (empty name / short desc / js link / 6 links) | 200; each refused with its message; request count unchanged | Passed |
| D | Valid submit with `<script>` in description | 302 -> Details/3; request A = Pending; admin notified | Passed |
| E | Submit an already-verified brand | 200; "This brand is already verified." | Passed |
| F | Submit a brand the user does not own | 200; "You do not own this brand." | Passed |
| G | Request info without note / with note | no note -> stays Pending; with note -> NeedsMoreInfo(1); owner notified | Passed |
| H | Resubmit a NeedsMoreInfo request | 302 -> Details; Status back to Pending(0); admin notified | Passed |
| I | Resubmit while Pending | GET 302; POST 400/redirect refused; Status unchanged | Passed |
| J | Reject without reason | stays Pending(0); "A reason is required when rejecting." | Passed |
| K | Approve with a stale token | refused ("Please refresh and try again."); Status unchanged | Passed |
| L | Approve with a valid token | 302 -> Details; Status 2; GadgetHub IsVerified=1; owner notified | Passed |
| M | RequestInfo / Reject / Resubmit after approval | all refused; Status stays 2 | Passed |
| R | History order on request A | 0 Submitted, 2 MoreInfo, 1 Resubmitted, 3 Approved (append-only) | Passed |

### Badge, encoding, access, navbar (script r19B2.ps1)
| # | Case | Real result | Status |
|---|------|-------------|--------|
| N1 | Verified badge on Find Brands (inf2, Tech) | GadgetHub listed with the "Verified" badge | Passed |
| N2 | Verified badge on Match Results (owner2, GadgetHub) | header shows the "Verified" badge | Passed |
| N3 | HTML-encoding of `<script>` in description/note | raw `<script>` absent; `&lt;script&gt;` present; `rel="noopener noreferrer"` on links | Passed |
| N4 | Notifications | admin: "New verification request: GadgetHub." / "Verification request resubmitted: GadgetHub."; owner: "More information was requested..." / "Your verification request was approved." | Passed |
| N5 | Non-admin (owner2/inf2/member) Approve/Reject/RequestInfo | 302 -> AccessDenied | Passed |
| N6 | owner1 Details/A (not owner) / member / inf2 / anon | 404 / AccessDenied / AccessDenied / Login | Passed |
| N7 | Navbar per role | BrandOwner -> "Verification"; Admin -> "Verification Queue"; Member -> none | Passed |
| N8 | Logout | 302 -> / | Passed |

### Validation messages (script r19C.ps1)
| # | Case | Real result | Status |
|---|------|-------------|--------|
| V1 | Open request exists | 200; "...already exists..." | Passed |
| V2 | Reject without reason | 200; "A reason is required when rejecting."; stays Pending | Passed |
| V3 | Request info without note | 200; note required message; stays Pending | Passed |
| V4 | Already-verified brand | 200; "This brand is already verified." | Passed |
| V5 | Brand not owned | 200; "You do not own this brand." | Passed |
| V6 | Empty business name | 200; "The BusinessName field is required." | Passed |
| V7 | Description < 20 chars | 200; "...at least 20 characters." | Passed |
| V8 | Non-http link | 200; "Invalid link (must be http or https)..." | Passed |
| V9 | 6 links | 200; "At most 5 links are allowed." | Passed |

### Mine page UI (script test_mine.ps1 / test_mine2.ps1)
| # | Case | Real result | Status |
|---|------|-------------|--------|
| U1 | owner1 (all brands verified) sees explanatory note | `<span class="text-muted small">All your brands are verified or already have an open request.</span>` | Passed |
| U2 | owner2 (Rejected request, GadgetHub unverified & no open) sees "New verification request" button | `<a class="btn btn-primary" href="/Verification/Submit">New verification request</a>` | Passed |
| U3 | owner2 (after submitting, open request exists) sees explanatory note | `<span class="text-muted small">All your brands are verified or already have an open request.</span>` | Passed |
| U4 | owner2 (NeedsMoreInfo request) sees "Resubmit" button in list row | `<a class="btn btn-sm btn-outline-success me-2" href="/Verification/Resubmit/5">Resubmit</a>` | Passed |
| U5 | Admin Queue has status filter dropdown | `<label class="form-label" for="status">Filter by status</label>` | Passed |
| U6 | Admin Queue has "Review" links for each request | `<a class="btn btn-sm btn-outline-primary" href="/Verification/Details/5">Review</a>` | Passed |

### Notes / caveats
- No unit-test project exists in the repo (single-project solution); all R19 tests are external curl scripts kept outside the repo.
- The Submit view's validation summary was moved outside the "no available brands" branch so service-level errors (open-exists / not-owned / already-verified) are displayed on crafted POSTs (commit with the R19 docs).
- After the run the DB was restored to the seed state: requests 1 (Pending) & 2 (Approved); events 1,2,3; GadgetHub IsVerified=0, Urban Threads IsVerified=1; test notifications removed.

## R20 Complaint & Moderation (EXECUTED � real HTTP, per-user cookie jars, anti-forgery tokens scraped per page; DB read back after each POST)

Seed state used: Complaint 1 = member ? GadgetHub (FakeBrand, Open, only Submitted event); Complaint 2 = inf1 ? GadgetHub (MisleadingInformation, Resolved, BrandOwnerWarned, Submitted + Resolved events); GadgetHub unverified; Urban Threads verified. Test-created complaint 3 (member ? Urban Threads, MisleadingInformation, Open) was deleted and seed rows restored after the run.

### Lifecycle & rules (script r20_test.ps1)
| # | Case | Real result | Status |
|---|------|-------------|--------|
| A | member submits against GadgetHub (seeded Open exists) | 200; "You already have an open complaint for this brand."; no new row | Passed |
| B | member submits against Urban Threads | 302 ? Details/3; new complaint created | Passed |
| C | member submits duplicate against Urban Threads | 200; "You already have an open complaint for this brand." | Passed |
| D | owner2 reports own brand GadgetHub | 200; "You cannot report your own brand." | Passed |
| E | admin tries to access Submit page | 302 ? AccessDenied | Passed |
| F | invalid inputs: no reason / short desc / unknown brand | 200; each refused with its message | Passed |
| G | admin StartInvestigation from Open | 302 ? Details; Status=UnderInvestigation; InvestigationStarted event; reporter notified | Passed |
| H | admin StartInvestigation from UnderInvestigation | 200; "Only open complaints can be investigated."; status unchanged | Passed |
| I | Resolve without note | 200; "A note is required when resolving."; status unchanged | Passed |
| J | Dismiss without note | 200; "A note is required when dismissing."; status unchanged | Passed |
| K | Resolve with BrandVerificationRevoked | 302 ? Details; Status=Resolved; Action=BrandVerificationRevoked; GadgetHub IsVerified=0; brand owner notified without reporter identity | Passed |
| L | After revocation, owner2 Verification/Submit lists GadgetHub | brand appears in dropdown (unverified, no open request) | Passed |
| M | non-admin tries admin actions (member StartInvestigation) | AccessDenied page | Passed |
| N | owner2 opens complaint about own brand (Details/1) | 404 | Passed |
| O | member opens someone else's complaint (Details/2) | 404 | Passed |
| P | anonymous opens Details/1 | 302 ? Login | Passed |
| Q | stale ConcurrencyToken (dummy GUID) on Resolve | "Please refresh and try again." | Passed |
| R | notifications | admin on submit (Id 166); reporter on investigation (167) and resolve (168); brand owner on revocation (169) without reporter identity | Passed |
| S | history order on complaint 2 | Submitted ? Resolved (append-only) | Passed |
| T | HTML encoding of `<script>` in description | raw `<script>` absent; `&#x27;`/`&lt;script&gt;` present in rendered text | Passed |
| U | Logout | 302 ? / | Passed |
| V | Navbar per role | BrandOwner/Member/Influencer ? "Complaints"; Admin ? "Complaint Queue" | Passed |
| W | _ReportBrandLink on FindBrands (inf2) | "Report" link present for each brand | Passed |
| X | _ReportBrandLink on MatchResults (owner2) | "Report" link present for matched brand | Passed |

### Notes / caveats
- Complaint 2 was seeded as Resolved (BrandOwnerWarned) with full history; test actions cycled Complaint 1 through Open ? UnderInvestigation ? Resolved(BrandVerificationRevoked).
- After the run the DB was restored to the seed state: Complaints 1 (Open) & 2 (Resolved, BrandOwnerWarned); events 1,2,3; GadgetHub IsVerified=0, Urban Threads IsVerified=1; notifications back to 22.
- No unit-test project exists in the repo (single-project solution); all R20 tests are external curl scripts kept outside the repo.
- The "report a brand" link on FindBrands uses a Bootstrap icon (`#flag-fill`); ensure the SVG sprite is available or replace with text if needed.

## R2 Customizable Brand Identity Pages (EXECUTED — real HTTP, curl with per-user cookie jars, anti-forgery tokens scraped per page)

| # | Test | Expected | Status |
|---|---|---|---|
| A | Guest opens `/BrandPage/Details/1` | 200, header shows tagline, brand colours as CSS variables, no Report/Edit link | Passed (HTTP-level) |
| B | Guest opens `/BrandPage/Details/999` | 404 | Passed (HTTP-level) |
| C | Guest opens `/BrandPage/Mine` | 302 to Login | Passed (HTTP-level) |
| D | Member opens `/BrandPage/Mine` | 302 to AccessDenied | Passed (HTTP-level) |
| E | owner1 / owner2 open My Brands | owner1 sees Urban Threads; owner2 sees GadgetHub and Fresh Bites | Passed (HTTP-level) |
| F | owner1 creates a brand | 302 to `/BrandPage/Edit/{newId}`; brand starts unverified with an empty page | Passed (HTTP-level) |
| G | owner1 creates a brand named "gadgethub" | "A brand with this name already exists." (case-insensitive) | Passed (HTTP-level) |
| H | owner1 GET/POST Edit for GadgetHub (owner2's brand) | 404 for both; nothing changed | Passed (HTTP-level) |
| I | POST Edit without anti-forgery token | 400 | Passed (HTTP-level) |
| J | Upload a text file renamed to .png | "Logo: The file is not a valid image." (magic-byte check) | Passed (HTTP-level) |
| K | Upload a .txt file | "Logo: Only .jpg, .jpeg, .png and .webp images are allowed." | Passed (HTTP-level) |
| L | Upload a 2.1 MB file | "Logo: Images must be 2 MB or smaller." | Passed (HTTP-level) |
| M | Instagram link `javascript:alert(1)` | "Instagram link must be a full http or https URL." | Passed (HTTP-level) |
| N | Primary colour `red;background:url(x)` | "Colour must be a hex value like #1A2B3C." | Passed (HTTP-level) |
| O | Upload a valid PNG logo, then a second one | file saved under `wwwroot/uploads/brands/{id}/` with a GUID name; the first file is deleted on replace | Passed (HTTP-level) |
| P | Tick "Remove logo" | logo file deleted, page falls back to initials | Passed (HTTP-level) |
| Q | Tagline `Hi <script>alert(1)</script>` | rendered encoded (`&lt;script&gt;`) | Passed (HTTP-level) |
| R | Light primary colour (#FFCC00) | header text switches to dark (#212529) for contrast | Passed (HTTP-level) |
| S | Tabs (About / Contact) switch, `#contact` hash opens the Contact tab | works in the browser | Not run (requires browser) |

## R1 Brand Directory & Discovery (EXECUTED — real HTTP, curl, guest and owner cookie jars; DB read back with the mysql client)

| # | Test | Expected | Status |
|---|---|---|---|
| A | Guest opens `/BrandDirectory` | 200; all brands shown A-Z (Fresh Bites, GadgetHub, Urban Threads) | Passed (HTTP-level) |
| B | Keyword `gadget` (name) | only GadgetHub | Passed (HTTP-level) |
| C | Keyword `honest` (matches only GadgetHub's page tagline) | only GadgetHub | Passed (HTTP-level) |
| D | Category chips | every category with its brand count (Beauty 0, Fashion 1, Food 1, Tech 1) | Passed (HTTP-level) |
| E | `CategoryId=2` (Food) | only Fresh Bites | Passed (HTTP-level) |
| F | Verified only | only Urban Threads | Passed (HTTP-level) |
| G | Sort newest | highest Id first | Passed (HTTP-level) |
| H | Sort verified first | Urban Threads first, then the rest A-Z | Passed (HTTP-level) |
| I | Keyword with no match | "No brands match your search." with a "Show all brands" link | Passed (HTTP-level) |
| J | 15 brands (11 temporary test brands created over HTTP) | page 1 shows 12 cards; page 2 shows 3 and "Showing 13–15 of 15 brands"; test brands deleted afterwards | Passed (HTTP-level) |
| K | `Page=99` | clamped to the last page, 200 | Passed (HTTP-level) |
| L | Keyword `<script>` | echoed encoded in the search box (`&lt;script&gt;`) | Passed (HTTP-level) |
| M | Navbar "Brands" link and Home "Browse Brands" card | visible to guests and all roles | Passed (HTTP-level) |
| N | Pagination links keep keyword/category/verified/sort | links built from the current filters (`DirUrl` helper) | Pass (code review) |
| O | Rating filter/sort | not available: ratings come from R6 (teammate); placeholder text shown | Not run (depends on R6) |

## R3 Brand Products & Collections (EXECUTED — real HTTP, curl with per-user cookie jars, anti-forgery tokens scraped per page; DB read back with the mysql client)

| # | Test | Expected | Status |
|---|---|---|---|
| A | Seeder | Urban Threads 5, GadgetHub 5, Fresh Bites 4 products; 6 collections | Passed (HTTP-level) |
| B | Brand page Products tab (Urban Threads) | "Products 5" badge; groups Essentials, Winter Drop, then "Other products" | Passed (HTTP-level) |
| C | Guest `/Product/Browse` | 200, 14 products | Passed (HTTP-level) |
| D | Browse `CategoryId=3` (Tech) | only GadgetHub's 5 products | Passed (HTTP-level) |
| E | Browse price 30–50, price ascending | Office Snack Box, Boom Mini Speaker, Protein Box, 65W GaN Charger, FitBand Lite | Passed (HTTP-level) |
| F | Browse keyword `kit` / brand name `gadget` | the two meal kits / all GadgetHub products | Passed (HTTP-level) |
| G | Browse `MinPrice=-5` | filter ignored, 200 | Passed (HTTP-level) |
| H | Guest product details (Pulse Smartwatch) | price $199.00, "More from Wearables", no Edit link | Passed (HTTP-level) |
| I | `/Product/Details/9999` | 404 | Passed (HTTP-level) |
| J | Manage own brand / owner2's brand / as Member / as guest | 200 / 404 / AccessDenied / Login | Passed (HTTP-level) |
| K | Create product with another brand's collection | "Please choose one of this brand's collections." | Passed (HTTP-level) |
| L | Create product with price -1 | "Price must be between 0 and 1,000,000." | Passed (HTTP-level) |
| M | owner1 posts a product for GadgetHub | 404, nothing created | Passed (HTTP-level) |
| N | Create valid product with PNG image and a collection | 302 to Manage; DB row with price 12.50, collection set, image under `/uploads/brands/1/` | Passed (HTTP-level) |
| O | owner1 GET/POST Edit and POST Delete on an owner2 product | 404 for all three; product unchanged | Passed (HTTP-level) |
| P | Edit own product to unavailable | DB updated; details page shows "Currently unavailable" | Passed (HTTP-level) |
| Q | Delete own product | row deleted and its image file removed | Passed (HTTP-level) |
| R | Create collection / duplicate name (different case) / empty name | "Collection created." / "This brand already has a collection with that name." / "Collection name is required." | Passed (HTTP-level) |
| S | owner1 creates a collection for GadgetHub | 404 | Passed (HTTP-level) |
| T | Rename collection to an existing name / to a new name | error message / 302 saved | Passed (HTTP-level) |
| U | owner1 GET Edit / POST Delete on an owner2 collection | 404 | Passed (HTTP-level) |
| V | Delete own collection "Essentials" | collection removed; its 2 products kept with `CollectionId = NULL` (restored afterwards) | Passed (HTTP-level) |
| W | POST Delete without anti-forgery token | 400 | Passed (HTTP-level) |
| X | Product image upload validation | same `ImageStorageService` checks as R2 tests J–L | Pass (code review) |
| Y | Delete confirmation dialogs, "#products" tab link from product breadcrumb | works in the browser | Not run (requires browser) |

## R4 Brand Campaigns & Promotions (EXECUTED — real HTTP, curl with per-user cookie jars, anti-forgery tokens scraped per page, ConcurrencyToken read from the DB; DB read back with the mysql client)

| # | Test | Expected | Status |
|---|---|---|---|
| A | Seeder | per brand: 1 Active (with 1 promotion), 1 Draft, 1 Completed campaign | Passed (HTTP-level) |
| B | Guest `/Campaign` | only Active, not-ended campaigns: Winter Drop Launch, Smartwatch Week, Healthy January | Passed (HTTP-level) |
| C | Filter by type Discount / category Food / keyword `smart` | Smartwatch Week / Healthy January / Smartwatch Week | Passed (HTTP-level) |
| D | `Type=Nope` | filter ignored, 200 | Passed (HTTP-level) |
| E | Brand page Campaigns tab (Urban Threads) | "Campaigns 1" badge, Current and Past sections, "Up to 15% off" | Passed (HTTP-level) |
| F | Guest opens Active / Draft / Completed campaign | 200 with promotion code and "Valid now" / 404 / 200 | Passed (HTTP-level) |
| G | Owner opens own Draft | Edit, Launch, Cancel, Delete draft actions shown | Passed (HTTP-level) |
| H | owner2 opens owner1's Draft | 404 | Passed (HTTP-level) |
| I | Manage own brand / other owner's brand / as Member | 200 / 404 / AccessDenied | Passed (HTTP-level) |
| J | Create with end date before start date | "The end date must be on or after the start date." | Passed (HTTP-level) |
| K | Create valid campaign | 302 to Details; status Draft (0) | Passed (HTTP-level) |
| L | owner2 creates a campaign for brand 1 | 404 | Passed (HTTP-level) |
| M | Promotion with code `winter15` (already used in another campaign of the brand) | "The code WINTER15 is already used by another promotion of this brand." | Passed (HTTP-level) |
| N | Promotion dates outside the campaign | "Promotion dates must be within the campaign (start to end)." | Passed (HTTP-level) |
| O | Promotion discount 95% | "Discount must be between 1 and 90 percent." | Passed (HTTP-level) |
| P | Valid promotion with code `test-10` | added; stored upper-case `TEST-10` | Passed (HTTP-level) |
| Q | Launch with the token from before the promotion was added | "This campaign was changed by someone else. Please refresh and try again."; still Draft | Passed (HTTP-level) |
| R | owner2 launches owner1's campaign | 404 | Passed (HTTP-level) |
| S | Launch with current token | Active (1); campaign appears on the public list | Passed (HTTP-level) |
| T | Launch again / delete an Active campaign | "Only a Draft campaign can be launched." / "Only Draft campaigns can be deleted. Cancel it instead." | Passed (HTTP-level) |
| U | Edit with a stale token | stale message | Passed (HTTP-level) |
| V | Edit end date so an existing promotion falls outside | "Some promotions fall outside the new dates. Adjust or delete them first." | Passed (HTTP-level) |
| W | Complete; then Cancel / Edit / delete a promotion of the Completed campaign | Completed (2); then "Only a Draft or Active campaign can be cancelled." / "can no longer be edited" / "Promotions of a Completed campaign can no longer be changed." | Passed (HTTP-level) |
| X | Launch a Draft whose end date has passed | "This campaign's end date has passed. Edit the dates before launching." | Passed (HTTP-level) |
| Y | Delete a Draft | 302 to Manage; campaign and its promotions removed | Passed (HTTP-level) |
| Z | POST Cancel without anti-forgery token | 400 | Passed (HTTP-level) |
| AA | Confirm dialogs on Complete/Cancel/Delete | shown in the browser | Not run (requires browser) |

Test campaigns were deleted afterwards (9 seeded campaigns and 3 promotions remain).

## R5 Brand Event & Announcement Management (EXECUTED — real HTTP, curl with per-user cookie jars, anti-forgery tokens scraped per page; DB read back with the mysql client; run on 2026-12-16)

| # | Test | Expected | Status |
|---|---|---|---|
| A | Seeder | per brand: 1 past event, 1 upcoming event, 1 scheduled announcement (PublishAt in the future) | Passed (HTTP-level) |
| B | Guest `/Event` | only published, upcoming, not-cancelled events in start order: Smartwatch Week Flash Sale, Winter Drop Sample Sale, Healthy January Kickoff | Passed (HTTP-level) |
| C | Filter type Sale / category Food / `Type=xyz` | the two sales / Healthy January Kickoff / filter ignored, 200 | Passed (HTTP-level) |
| D | Brand page Events tab (Urban Threads) | "Events 1" badge, upcoming Winter Drop Sample Sale, past Pop-up Store Opening; scheduled preview NOT shown | Passed (HTTP-level) |
| E | Guest / owner2 open a scheduled event | 404 for both | Passed (HTTP-level) |
| F | Owner opens own scheduled event / Manage | details show "Scheduled · publishes 2026-12-26 09:00"; Manage lists it | Passed (HTTP-level) |
| G | Manage another owner's brand / as Member | 404 / AccessDenied | Passed (HTTP-level) |
| H | Calendar, current month, all brands | "December 2026", "5 event(s) this month", 5 week rows, next link to 2027-01 | Passed (HTTP-level) |
| I | Calendar `brandId=1` / `brandId=999` / `month=13` | only Urban Threads events / 404 / falls back to the current month | Passed (HTTP-level) |
| J | Create with end before start / 200-day event / publish time after the event | "The end must be on or after the start." / "at most 90 days" / "The publish time must be before the event ends." | Passed (HTTP-level) |
| K | owner2 creates an event for brand 1 | 404 | Passed (HTTP-level) |
| L | Create a 3-day event | "Event published."; appears on 3 calendar days | Passed (HTTP-level) |
| M | Location `<b>Shop</b>` | rendered encoded | Passed (HTTP-level) |
| N | Create with Publish at tomorrow | "Event scheduled. It becomes public on …"; guest details 404 and not in the public list | Passed (HTTP-level) |
| O | owner2 GET Edit / POST Cancel / POST Delete on owner1's event | 404 for all three | Passed (HTTP-level) |
| P | Edit own event | title and type updated | Passed (HTTP-level) |
| Q | Cancel; cancel again; edit the cancelled event | IsCancelled = 1; "This event is already cancelled."; "A cancelled event can no longer be edited." | Passed (HTTP-level) |
| R | Cancelled event | details still public with a "Cancelled" badge; left out of the upcoming list | Passed (HTTP-level) |
| S | POST Delete without anti-forgery token | 400 | Passed (HTTP-level) |
| T | Delete own events | removed (9 seeded events remain) | Passed (HTTP-level) |
| U | datetime-local inputs, confirm dialogs, calendar layout on mobile | work in the browser | Not run (requires browser) |

### R1-R5 regression check (EXECUTED after R5)
- inf3 (Beauty) FindBrands still shows "No matching brands found" (R12 test #30 unaffected by the new Fresh Bites brand); inf1 still finds Urban Threads.
- Proposal/Mine, Collaboration/Mine, Verification/Mine (owner1), Verification/Queue and Complaint/Queue (admin), Complaint/Mine (member), InfluencerMatch (owner1) all return 200.
- Brand page Report link (R20) shows for a member and is hidden for the brand's owner.
- Guest navbar shows Brands, Products, Campaigns and Events. No `fail:` lines in the application log.
