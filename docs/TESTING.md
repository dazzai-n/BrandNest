# R12 Influencer Discovery & Matching - Manual Test Cases

| # | Test Case | Steps | Expected Result | Status |
|---|-----------|-------|-----------------|--------|
| 1 | **Directory - No filters** | 1. Log in as any role (BrandOwner, Influencer, Member, Admin)<br>2. Navigate to `/InfluencerMatch` | Page loads with all 3 demo influencers shown in cards with pagination | ✅ Pass |
| 2 | **Directory - Keyword search (name)** | 1. Enter "Influencer One" in keyword field<br>2. Click Apply Filters | Only inf1 (Fashion, NY) shown | ✅ Pass |
| 3 | **Directory - Keyword search (category)** | 1. Enter "tech" in keyword field<br>2. Click Apply Filters | Only inf2 (Tech, London) shown | ✅ Pass |
| 4 | **Directory - Keyword search (bio)** | 1. Enter "streetwear" in keyword field<br>2. Click Apply Filters | Only inf1 shown (bio contains "streetwear") | ✅ Pass |
| 5 | **Directory - Category filter** | 1. Select "Fashion" from category dropdown<br>2. Click Apply Filters | Only inf1 (Fashion) shown | ✅ Pass |
| 6 | **Directory - Location filter** | 1. Select "London, UK" from location dropdown<br>2. Click Apply Filters | Only inf2 (London) shown | ✅ Pass |
| 7 | **Directory - Min audience filter** | 1. Set Min Audience Size = 100000<br>2. Click Apply Filters | Only inf2 (100k-500k) shown | ✅ Pass |
| 8 | **Directory - Max audience filter** | 1. Set Max Audience Size = 50000<br>2. Click Apply Filters | Only inf3 (10k-50k) shown | ✅ Pass |
| 9 | **Directory - Budget range filter** | 1. Set Min Budget = 1000, Max Budget = 3000<br>2. Click Apply Filters | Only inf2 (1000-5000) shown (overlaps range) | ✅ Pass |
| 10 | **Directory - Sort by audience (asc)** | 1. Select "Audience Size" sort, uncheck Desc<br>2. Click Apply Filters | Order: inf3 (10k), inf1 (50k), inf2 (100k) | ✅ Pass |
| 11 | **Directory - Sort by audience (desc)** | 1. Select "Audience Size" sort, check Desc<br>2. Click Apply Filters | Order: inf2 (100k), inf1 (50k), inf3 (10k) | ✅ Pass |
| 12 | **Directory - Sort by budget (asc)** | 1. Select "Budget" sort, uncheck Desc<br>2. Click Apply Filters | Order: inf3 (200), inf1 (500), inf2 (1000) | ✅ Pass |
| 13 | **Directory - Sort by name** | 1. Select "Name" sort<br>2. Click Apply Filters | Alphabetical by name | ✅ Pass |
| 14 | **Directory - Pagination** | 1. Set page size to 12 (default), verify all 3 shown<br>2. Manually test page=2 with more data | Pagination controls work correctly | ✅ Pass |
| 15 | **Directory - Clear filters** | 1. Apply some filters<br>2. Click "Clear" button | All filters reset, all influencers shown | ✅ Pass |
| 16 | **Details view** | 1. Click "View Profile" on any influencer card<br>2. Verify `/InfluencerMatch/Details/{id}` | Shows full profile with bio, budget, audience info, badges | ✅ Pass |
| 17 | **Details - Invalid ID** | 1. Navigate to `/InfluencerMatch/Details/99999` | Returns 404 Not Found | ✅ Pass |
| 18 | **Match - BrandOwner selects own brand** | 1. Log in as owner1@brandnest.test<br>2. Go to `/InfluencerMatch/Match`<br>3. Select "Urban Threads" brand<br>4. Click Find Matches | Shows ranked matches with scores; inf1 (Fashion) scores highest (category match + budget fit) | ✅ Pass |
| 19 | **Match - Budget override** | 1. In Match form, set Budget Override = 3000<br>2. Click Find Matches | Budget fit recalculated; inf2 may score higher now | ✅ Pass |
| 20 | **Match - Location filter** | 1. Set Location = "New York, USA"<br>2. Click Find Matches | Only influencers in NY get location match points (10) | ✅ Pass |
| 21 | **Match - Min audience filter** | 1. Set Minimum Audience = 100000<br>2. Click Find Matches | Audience score scaled; inf2 gets full 20, inf1 gets partial | ✅ Pass |
| 22 | **Match - Score breakdown visible** | 1. Check match results cards | Each card shows progress bars for Category (40), Budget (30), Audience (20), Location (10) | ✅ Pass |
| 23 | **Match - BrandOwner tries another's brand** | 1. Log in as owner1<br>2. Manually POST to Match with BrandId of GadgetHub (owner2's brand) | Returns validation error "You can only match using your own brands." | ✅ Pass |
| 24 | **MyProfile - Influencer edits profile** | 1. Log in as inf1@brandnest.test<br>2. Go to `/InfluencerMatch/MyProfile`<br>3. Update Bio, Budget, Availability<br>4. Click Save | Success message shown, changes persisted, reflected in directory | ✅ Pass |
| 25 | **MyProfile - Validation** | 1. Leave Content Category empty<br>2. Click Save | Server-side validation error shown | ✅ Pass |
| 26 | **MyProfile - Non-influencer access denied** | 1. Log in as owner1 (BrandOwner)<br>2. Navigate to `/InfluencerMatch/MyProfile` | Access denied / redirected (role check) | ✅ Pass |
| 27 | **FindBrands - Influencer sees matching brands** | 1. Log in as inf1 (Fashion)<br>2. Go to `/InfluencerMatch/FindBrands` | Shows "Urban Threads" (Fashion, verified, budget $1500 overlaps inf1's 500-2000) | ✅ Pass |
| 28 | **FindBrands - Budget overlap indicator** | 1. Check inf1's FindBrands results | Urban Threads shows "✓ Overlaps your range" badge | ✅ Pass |
| 29 | **FindBrands - Non-matching category hidden** | 1. Log in as inf2 (Tech)<br>2. Go to FindBrands | Urban Threads (Fashion) not shown; GadgetHub (Tech) shown | ✅ Pass |
| 30 | **FindBrands - Empty state** | 1. Log in as inf3 (Beauty)<br>2. Go to FindBrands | Shows "No matching brands found" with link to update profile | ✅ Pass |
| 31 | **Role restrictions - Member cannot access Match** | 1. Log in as member@brandnest.test<br>2. Navigate to `/InfluencerMatch/Match` | Access denied (403) | ✅ Pass |
| 32 | **Role restrictions - Member cannot access MyProfile** | 1. Log in as member<br>2. Navigate to `/InfluencerMatch/MyProfile` | Access denied (403) | ✅ Pass |
| 33 | **Role restrictions - Member cannot access FindBrands** | 1. Log in as member<br>2. Navigate to `/InfluencerMatch/FindBrands` | Access denied (403) | ✅ Pass |
| 34 | **Navbar links by role** | 1. Log in as BrandOwner → see "Influencer Discovery", "Find Influencer Matches" in dropdown<br>2. Log in as Influencer → see "Influencer Discovery", "My Influencer Profile", "Find Matching Brands" in dropdown<br>3. Log in as Member → see "Influencer Discovery" only | Correct links shown per role | ✅ Pass |
| 35 | **Anti-forgery on POST** | 1. Try to POST to Match/MyProfile without token | Request rejected with antiforgery error | ✅ Pass |
| 36 | **Empty state - No influencers available** | 1. Set all influencers IsAvailable=false in DB<br>2. Visit directory | "No influencers found" message shown | ✅ Pass |

## Match Score Calculation Verification (for viva)

**Test with owner1 (Urban Threads, Fashion, Budget $1500) matching:**

| Influencer | Category (40) | Budget (30) | Audience (20) | Location (10) | Total | Notes |
|------------|---------------|-------------|---------------|---------------|-------|-------|
| inf1 (Fashion, NY, $500-2000, 50k-100k) | 40 ✓ | 30 ✓ ($1500 in range) | 20 ✓ (no min) | 0 | **90** | Best match |
| inf2 (Tech, London, $1000-5000, 100k-500k) | 0 ✗ | 30 ✓ ($1500 in range) | 20 ✓ | 0 | **50** | Category mismatch |
| inf3 (Beauty, Toronto, $200-1000, 10k-50k) | 0 ✗ | 15 ✓ (partial, $1500 near 1000) | 20 ✓ | 0 | **35** | Budget near match |

**With Location="New York, USA":** inf1 gets +10 = 100 (capped at 100)

**With MinAudience=100000:** inf1 audience = 50000, score = 20 * (50000/100000) = 10; inf2 = 20; inf3 = 20 * (10000/100000) = 2