using BrandNest.Data;
using BrandNest.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace BrandNest.Services;

/// <summary>
/// R1: brand directory. All filtering, sorting and paging is done in the database query.
/// - Keyword: matches brand name, description or page tagline (case-insensitive).
/// - Category: exact category id.
/// - Verified only: Brand.IsVerified (set by R19, can be revoked by R20).
/// - Sort: name A-Z (default), newest first (highest Id), or verified first then name.
/// Rating filter/sort: ratings belong to R6 (Review/Rating), which is not built yet.
/// When R6 adds ratings, add an "average rating" column to the projection below and a
/// "rating" sort/min-rating filter here; the view already has a placeholder for it.
/// </summary>
public class BrandDirectoryService : IBrandDirectoryService
{
    private readonly AppDbContext _context;

    public BrandDirectoryService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<BrandDirectoryViewModel> SearchAsync(BrandDirectoryFilterViewModel filter, int pageSize = 12)
    {
        // Brands left-joined with their (optional) page so tagline/logo/colour can be searched and shown.
        var query = from b in _context.Brands.AsNoTracking()
                    join p in _context.BrandPages on b.Id equals p.BrandId into pages
                    from p in pages.DefaultIfEmpty()
                    select new { Brand = b, Page = p };

        if (!string.IsNullOrWhiteSpace(filter.Keyword))
        {
            var keyword = filter.Keyword.Trim().ToLower();
            query = query.Where(x =>
                x.Brand.Name.ToLower().Contains(keyword) ||
                (x.Brand.Description != null && x.Brand.Description.ToLower().Contains(keyword)) ||
                (x.Page != null && x.Page.Tagline != null && x.Page.Tagline.ToLower().Contains(keyword)));
        }

        if (filter.CategoryId is > 0)
        {
            query = query.Where(x => x.Brand.CategoryId == filter.CategoryId);
        }

        if (filter.VerifiedOnly)
        {
            query = query.Where(x => x.Brand.IsVerified);
        }

        query = filter.SortBy switch
        {
            "newest" => query.OrderByDescending(x => x.Brand.Id),
            "verified" => query.OrderByDescending(x => x.Brand.IsVerified).ThenBy(x => x.Brand.Name),
            _ => query.OrderBy(x => x.Brand.Name)
        };

        var total = await query.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        var page = Math.Clamp(filter.Page, 1, totalPages);
        filter.Page = page;

        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new BrandCardViewModel
            {
                BrandId = x.Brand.Id,
                Name = x.Brand.Name,
                CategoryName = x.Brand.Category != null ? x.Brand.Category.Name : "",
                IsVerified = x.Brand.IsVerified,
                Description = x.Brand.Description,
                Tagline = x.Page != null ? x.Page.Tagline : null,
                LogoPath = x.Page != null ? x.Page.LogoPath : null,
                PrimaryColor = x.Page != null && x.Page.PrimaryColor != null ? x.Page.PrimaryColor : BrandColors.DefaultPrimary
            })
            .ToListAsync();

        // Colours are re-validated before they reach a style attribute.
        foreach (var item in items)
        {
            item.PrimaryColor = BrandColors.SafeOrDefault(item.PrimaryColor, BrandColors.DefaultPrimary);
        }

        // Category chips: every category with its brand count (counts ignore the other filters).
        var categories = await _context.Categories.AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new CategoryCountViewModel
            {
                CategoryId = c.Id,
                Name = c.Name,
                BrandCount = _context.Brands.Count(b => b.CategoryId == c.Id)
            })
            .ToListAsync();

        return new BrandDirectoryViewModel
        {
            Filter = filter,
            Categories = categories,
            TotalBrands = categories.Sum(c => c.BrandCount),
            Results = new PagedResult<BrandCardViewModel>
            {
                Items = items,
                TotalCount = total,
                PageNumber = page,
                PageSize = pageSize
            }
        };
    }
}
