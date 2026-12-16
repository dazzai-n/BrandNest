using System.Text.RegularExpressions;
using BrandNest.Data;
using BrandNest.Models;
using BrandNest.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace BrandNest.Services;

/// <summary>
/// R2: brand creation and identity-page customization.
/// Rules:
/// - Only the brand's owner can edit it (checked with BrandAccess.IsOwnerAsync).
/// - Brand names are unique (case-insensitive).
/// - Colours must be #RRGGBB; website/social links must be absolute http(s) URLs.
/// - Images are validated BEFORE anything is saved; old images are deleted only after a successful save.
/// </summary>
public class BrandPageService : IBrandPageService
{
    private readonly AppDbContext _context;
    private readonly IImageStorageService _images;
    private readonly IProductService _productService;
    private readonly ICampaignService _campaignService;
    private readonly IEventService _eventService;

    public BrandPageService(AppDbContext context, IImageStorageService images,
        IProductService productService, ICampaignService campaignService, IEventService eventService)
    {
        _context = context;
        _images = images;
        _productService = productService;
        _campaignService = campaignService;
        _eventService = eventService;
    }

    public async Task<List<CategoryOptionViewModel>> GetCategoriesAsync()
    {
        return await _context.Categories
            .OrderBy(c => c.Name)
            .Select(c => new CategoryOptionViewModel { Id = c.Id, Name = c.Name })
            .ToListAsync();
    }

    public async Task<List<MyBrandItemViewModel>> GetMineAsync(string ownerUserId)
    {
        return await (from b in _context.Brands
                      where b.OwnerId == ownerUserId
                      join p in _context.BrandPages on b.Id equals p.BrandId into pages
                      from p in pages.DefaultIfEmpty()
                      orderby b.Name
                      select new MyBrandItemViewModel
                      {
                          BrandId = b.Id,
                          Name = b.Name,
                          CategoryName = b.Category != null ? b.Category.Name : "",
                          IsVerified = b.IsVerified,
                          LogoPath = p != null ? p.LogoPath : null,
                          Tagline = p != null ? p.Tagline : null
                      }).ToListAsync();
    }

    public async Task<IBrandPageService.BrandPageActionResult> CreateBrandAsync(string ownerUserId, BrandCreateViewModel model)
    {
        var name = model.Name.Trim();
        if (name.Length < 2) return IBrandPageService.BrandPageActionResult.Fail("Brand name must be at least 2 characters.");

        if (!await _context.Categories.AnyAsync(c => c.Id == model.CategoryId))
            return IBrandPageService.BrandPageActionResult.Fail("Please choose a valid category.");

        if (await NameTakenAsync(name, excludeBrandId: null))
            return IBrandPageService.BrandPageActionResult.Fail("A brand with this name already exists.");

        var brand = new Brand
        {
            Name = name,
            Description = Clean(model.Description),
            CategoryId = model.CategoryId,
            OwnerId = ownerUserId,
            IsVerified = false // verification is only granted through R19
        };

        // Brand and its empty page are saved together in one SaveChanges (one transaction).
        _context.Brands.Add(brand);
        _context.BrandPages.Add(new BrandPage
        {
            Brand = brand,
            PrimaryColor = BrandColors.DefaultPrimary,
            SecondaryColor = BrandColors.DefaultSecondary,
            UpdatedAt = DateTime.UtcNow
        });
        await _context.SaveChangesAsync();

        return IBrandPageService.BrandPageActionResult.Success(brand.Id);
    }

    public async Task<BrandPageEditViewModel?> GetForEditAsync(string ownerUserId, int brandId)
    {
        var brand = await _context.Brands.FirstOrDefaultAsync(b => b.Id == brandId && b.OwnerId == ownerUserId);
        if (brand == null) return null;

        var page = await GetOrCreatePageAsync(brand.Id);

        return new BrandPageEditViewModel
        {
            BrandId = brand.Id,
            Name = brand.Name,
            Description = brand.Description,
            CategoryId = brand.CategoryId,
            Categories = await GetCategoriesAsync(),
            Tagline = page.Tagline,
            About = page.About,
            PrimaryColor = BrandColors.SafeOrDefault(page.PrimaryColor, BrandColors.DefaultPrimary),
            SecondaryColor = BrandColors.SafeOrDefault(page.SecondaryColor, BrandColors.DefaultSecondary),
            ContactEmail = page.ContactEmail,
            ContactPhone = page.ContactPhone,
            WebsiteUrl = page.WebsiteUrl,
            FacebookUrl = page.FacebookUrl,
            InstagramUrl = page.InstagramUrl,
            XUrl = page.XUrl,
            YouTubeUrl = page.YouTubeUrl,
            TikTokUrl = page.TikTokUrl,
            CurrentLogoPath = page.LogoPath,
            CurrentBannerPath = page.BannerPath
        };
    }

    public async Task<IBrandPageService.BrandPageActionResult> UpdateAsync(string ownerUserId, BrandPageEditViewModel model)
    {
        // 1. Ownership.
        var brand = await _context.Brands.FirstOrDefaultAsync(b => b.Id == model.BrandId && b.OwnerId == ownerUserId);
        if (brand == null) return IBrandPageService.BrandPageActionResult.Fail("Brand not found.");

        // 2. Validate everything before changing anything.
        var name = model.Name.Trim();
        if (name.Length < 2) return IBrandPageService.BrandPageActionResult.Fail("Brand name must be at least 2 characters.");
        if (await NameTakenAsync(name, excludeBrandId: brand.Id))
            return IBrandPageService.BrandPageActionResult.Fail("A brand with this name already exists.");
        if (!await _context.Categories.AnyAsync(c => c.Id == model.CategoryId))
            return IBrandPageService.BrandPageActionResult.Fail("Please choose a valid category.");

        foreach (var color in new[] { model.PrimaryColor, model.SecondaryColor })
        {
            if (!string.IsNullOrWhiteSpace(color) && !Regex.IsMatch(color.Trim(), BrandColors.HexPattern))
                return IBrandPageService.BrandPageActionResult.Fail("Colours must be hex values like #1A2B3C.");
        }

        var links = new (string Label, string? Url)[]
        {
            ("Website", model.WebsiteUrl), ("Facebook", model.FacebookUrl), ("Instagram", model.InstagramUrl),
            ("X", model.XUrl), ("YouTube", model.YouTubeUrl), ("TikTok", model.TikTokUrl)
        };
        foreach (var (label, url) in links)
        {
            if (!string.IsNullOrWhiteSpace(url) && !BrandAccess.IsHttpUrl(url.Trim()))
                return IBrandPageService.BrandPageActionResult.Fail($"{label} link must be a full http or https URL.");
        }

        if (model.Logo != null)
        {
            var error = await _images.ValidateAsync(model.Logo);
            if (error != null) return IBrandPageService.BrandPageActionResult.Fail($"Logo: {error}");
        }
        if (model.Banner != null)
        {
            var error = await _images.ValidateAsync(model.Banner);
            if (error != null) return IBrandPageService.BrandPageActionResult.Fail($"Banner: {error}");
        }

        // 3. Apply changes.
        var page = await GetOrCreatePageAsync(brand.Id);

        brand.Name = name;
        brand.Description = Clean(model.Description);
        brand.CategoryId = model.CategoryId;

        page.Tagline = Clean(model.Tagline);
        page.About = Clean(model.About);
        page.PrimaryColor = Clean(model.PrimaryColor)?.ToUpperInvariant() ?? BrandColors.DefaultPrimary;
        page.SecondaryColor = Clean(model.SecondaryColor)?.ToUpperInvariant() ?? BrandColors.DefaultSecondary;
        page.ContactEmail = Clean(model.ContactEmail);
        page.ContactPhone = Clean(model.ContactPhone);
        page.WebsiteUrl = Clean(model.WebsiteUrl);
        page.FacebookUrl = Clean(model.FacebookUrl);
        page.InstagramUrl = Clean(model.InstagramUrl);
        page.XUrl = Clean(model.XUrl);
        page.YouTubeUrl = Clean(model.YouTubeUrl);
        page.TikTokUrl = Clean(model.TikTokUrl);
        page.UpdatedAt = DateTime.UtcNow;

        // Images: remember the old files and delete them only after the database save succeeds.
        var filesToDelete = new List<string?>();
        var newFiles = new List<string>();
        try
        {
            if (model.Logo != null)
            {
                filesToDelete.Add(page.LogoPath);
                page.LogoPath = await _images.SaveAsync(model.Logo, brand.Id);
                newFiles.Add(page.LogoPath);
            }
            else if (model.RemoveLogo)
            {
                filesToDelete.Add(page.LogoPath);
                page.LogoPath = null;
            }

            if (model.Banner != null)
            {
                filesToDelete.Add(page.BannerPath);
                page.BannerPath = await _images.SaveAsync(model.Banner, brand.Id);
                newFiles.Add(page.BannerPath);
            }
            else if (model.RemoveBanner)
            {
                filesToDelete.Add(page.BannerPath);
                page.BannerPath = null;
            }

            await _context.SaveChangesAsync();
        }
        catch
        {
            // Do not leave orphaned uploads behind if the save failed.
            foreach (var file in newFiles) _images.Delete(file);
            throw;
        }

        foreach (var file in filesToDelete) _images.Delete(file);
        return IBrandPageService.BrandPageActionResult.Success(brand.Id);
    }

    public async Task<BrandPageViewModel?> GetPublicPageAsync(int brandId, string? userId)
    {
        var brand = await _context.Brands
            .Include(b => b.Category)
            .AsNoTracking()
            .FirstOrDefaultAsync(b => b.Id == brandId);
        if (brand == null) return null;

        var page = await _context.BrandPages.AsNoTracking().FirstOrDefaultAsync(p => p.BrandId == brandId)
                   ?? new BrandPage { BrandId = brandId };

        var vm = new BrandPageViewModel
        {
            BrandId = brand.Id,
            Name = brand.Name,
            Description = brand.Description,
            CategoryName = brand.Category?.Name ?? "",
            IsVerified = brand.IsVerified,
            IsOwner = userId != null && brand.OwnerId == userId,
            IsAuthenticated = userId != null,
            LogoPath = page.LogoPath,
            BannerPath = page.BannerPath,
            Tagline = page.Tagline,
            About = page.About,
            PrimaryColor = BrandColors.SafeOrDefault(page.PrimaryColor, BrandColors.DefaultPrimary),
            SecondaryColor = BrandColors.SafeOrDefault(page.SecondaryColor, BrandColors.DefaultSecondary),
            ContactEmail = page.ContactEmail,
            ContactPhone = page.ContactPhone,
            UpdatedAt = page.UpdatedAt,
            // Links are re-checked on output so only http(s) URLs are ever rendered as hrefs.
            WebsiteUrl = BrandAccess.IsHttpUrl(page.WebsiteUrl) ? page.WebsiteUrl : null
        };

        AddLink(vm, "Facebook", page.FacebookUrl);
        AddLink(vm, "Instagram", page.InstagramUrl);
        AddLink(vm, "X", page.XUrl);
        AddLink(vm, "YouTube", page.YouTubeUrl);
        AddLink(vm, "TikTok", page.TikTokUrl);

        // Tabs contributed by the other brand features.
        vm.Catalog = await _productService.GetBrandCatalogAsync(brandId); // R3
        vm.Campaigns = await _campaignService.GetBrandCampaignsAsync(brandId); // R4
        vm.Events = await _eventService.GetBrandTimelineAsync(brandId); // R5

        return vm;
    }

    public async Task<int> BackfillPagesAsync()
    {
        var missing = await _context.Brands
            .Where(b => !_context.BrandPages.Any(p => p.BrandId == b.Id))
            .Select(b => b.Id)
            .ToListAsync();

        foreach (var brandId in missing)
        {
            _context.BrandPages.Add(new BrandPage
            {
                BrandId = brandId,
                PrimaryColor = BrandColors.DefaultPrimary,
                SecondaryColor = BrandColors.DefaultSecondary,
                UpdatedAt = DateTime.UtcNow
            });
        }

        if (missing.Count > 0) await _context.SaveChangesAsync();
        return missing.Count;
    }

    // ---- Helpers -------------------------------------------------------------

    /// <summary>Loads the brand's page, creating an empty (tracked, unsaved) one if the brand has none yet.</summary>
    private async Task<BrandPage> GetOrCreatePageAsync(int brandId)
    {
        var page = await _context.BrandPages.FirstOrDefaultAsync(p => p.BrandId == brandId);
        if (page != null) return page;

        page = new BrandPage
        {
            BrandId = brandId,
            PrimaryColor = BrandColors.DefaultPrimary,
            SecondaryColor = BrandColors.DefaultSecondary,
            UpdatedAt = DateTime.UtcNow
        };
        _context.BrandPages.Add(page);
        return page;
    }

    private Task<bool> NameTakenAsync(string name, int? excludeBrandId)
    {
        var lower = name.ToLower();
        return _context.Brands.AnyAsync(b => b.Name.ToLower() == lower && (excludeBrandId == null || b.Id != excludeBrandId));
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static void AddLink(BrandPageViewModel vm, string label, string? url)
    {
        if (BrandAccess.IsHttpUrl(url)) vm.SocialLinks.Add(new BrandLinkViewModel { Label = label, Url = url! });
    }
}
