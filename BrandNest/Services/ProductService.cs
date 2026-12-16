using BrandNest.Data;
using BrandNest.Models;
using BrandNest.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace BrandNest.Services;

/// <summary>
/// R3: products and collections.
/// Rules:
/// - Only the brand's owner can create, edit or delete its products and collections.
/// - A product can only be put in a collection of the SAME brand.
/// - Collection names are unique within a brand (case-insensitive).
/// - Limits: 500 products and 50 collections per brand; price 0 - 1,000,000.
/// - Product images are validated before saving; replaced/removed images are deleted after a successful save.
/// </summary>
public class ProductService : IProductService
{
    public const int MaxProductsPerBrand = 500;
    public const int MaxCollectionsPerBrand = 50;

    private readonly AppDbContext _context;
    private readonly IImageStorageService _images;

    public ProductService(AppDbContext context, IImageStorageService images)
    {
        _context = context;
        _images = images;
    }

    // ---- Owner: read ------------------------------------------------------------

    public async Task<ProductManageViewModel?> GetManageAsync(string ownerUserId, int brandId)
    {
        var brand = await OwnedBrandAsync(ownerUserId, brandId);
        if (brand == null) return null;

        return new ProductManageViewModel
        {
            BrandId = brand.Id,
            BrandName = brand.Name,
            Products = await _context.Products.AsNoTracking()
                .Where(p => p.BrandId == brandId)
                .OrderBy(p => p.Name)
                .Select(p => new ProductRowViewModel
                {
                    Id = p.Id,
                    Name = p.Name,
                    Price = p.Price,
                    CollectionName = p.Collection != null ? p.Collection.Name : null,
                    ImagePath = p.ImagePath,
                    IsAvailable = p.IsAvailable
                }).ToListAsync(),
            Collections = await CollectionRowsAsync(brandId),
            NewCollection = new CollectionFormViewModel { BrandId = brand.Id, BrandName = brand.Name }
        };
    }

    public async Task<ProductFormViewModel?> GetCreateFormAsync(string ownerUserId, int brandId)
    {
        var brand = await OwnedBrandAsync(ownerUserId, brandId);
        if (brand == null) return null;

        return new ProductFormViewModel
        {
            BrandId = brand.Id,
            BrandName = brand.Name,
            Collections = await GetCollectionOptionsAsync(brand.Id)
        };
    }

    public async Task<ProductFormViewModel?> GetEditFormAsync(string ownerUserId, int productId)
    {
        var product = await _context.Products.AsNoTracking()
            .Include(p => p.Brand)
            .FirstOrDefaultAsync(p => p.Id == productId && p.Brand!.OwnerId == ownerUserId);
        if (product == null) return null;

        return new ProductFormViewModel
        {
            Id = product.Id,
            BrandId = product.BrandId,
            BrandName = product.Brand!.Name,
            Name = product.Name,
            Description = product.Description,
            Price = product.Price,
            CollectionId = product.CollectionId,
            IsAvailable = product.IsAvailable,
            CurrentImagePath = product.ImagePath,
            Collections = await GetCollectionOptionsAsync(product.BrandId)
        };
    }

    public async Task<List<CollectionOptionViewModel>> GetCollectionOptionsAsync(int brandId)
    {
        return await _context.Collections.AsNoTracking()
            .Where(c => c.BrandId == brandId)
            .OrderBy(c => c.Name)
            .Select(c => new CollectionOptionViewModel { Id = c.Id, Name = c.Name })
            .ToListAsync();
    }

    // ---- Owner: products ------------------------------------------------------------

    public async Task<IProductService.ProductActionResult> CreateProductAsync(string ownerUserId, ProductFormViewModel model)
    {
        var brand = await OwnedBrandAsync(ownerUserId, model.BrandId);
        if (brand == null) return IProductService.ProductActionResult.Missing();

        if (await _context.Products.CountAsync(p => p.BrandId == brand.Id) >= MaxProductsPerBrand)
            return IProductService.ProductActionResult.Fail($"A brand can have at most {MaxProductsPerBrand} products.");

        var error = await ValidateProductAsync(model, brand.Id);
        if (error != null) return IProductService.ProductActionResult.Fail(error);

        var product = new Product
        {
            BrandId = brand.Id,
            Name = model.Name.Trim(),
            Description = Clean(model.Description),
            Price = model.Price,
            CollectionId = model.CollectionId,
            IsAvailable = model.IsAvailable,
            CreatedAt = DateTime.UtcNow
        };

        string? savedImage = null;
        try
        {
            if (model.Image != null) product.ImagePath = savedImage = await _images.SaveAsync(model.Image, brand.Id);
            _context.Products.Add(product);
            await _context.SaveChangesAsync();
        }
        catch
        {
            _images.Delete(savedImage); // no orphaned upload if the save failed
            throw;
        }

        // R16 hook (teammate): followers of this brand could be notified about the new product here.
        return IProductService.ProductActionResult.Success(product.Id, brand.Id);
    }

    public async Task<IProductService.ProductActionResult> UpdateProductAsync(string ownerUserId, ProductFormViewModel model)
    {
        var product = await _context.Products
            .Include(p => p.Brand)
            .FirstOrDefaultAsync(p => p.Id == model.Id && p.Brand!.OwnerId == ownerUserId);
        if (product == null) return IProductService.ProductActionResult.Missing();

        var error = await ValidateProductAsync(model, product.BrandId);
        if (error != null) return IProductService.ProductActionResult.Fail(error);

        product.Name = model.Name.Trim();
        product.Description = Clean(model.Description);
        product.Price = model.Price;
        product.CollectionId = model.CollectionId;
        product.IsAvailable = model.IsAvailable;

        string? oldImage = null;
        string? newImage = null;
        try
        {
            if (model.Image != null)
            {
                oldImage = product.ImagePath;
                product.ImagePath = newImage = await _images.SaveAsync(model.Image, product.BrandId);
            }
            else if (model.RemoveImage)
            {
                oldImage = product.ImagePath;
                product.ImagePath = null;
            }
            await _context.SaveChangesAsync();
        }
        catch
        {
            _images.Delete(newImage);
            throw;
        }

        _images.Delete(oldImage);
        return IProductService.ProductActionResult.Success(product.Id, product.BrandId);
    }

    public async Task<IProductService.ProductActionResult> DeleteProductAsync(string ownerUserId, int productId)
    {
        var product = await _context.Products
            .Include(p => p.Brand)
            .FirstOrDefaultAsync(p => p.Id == productId && p.Brand!.OwnerId == ownerUserId);
        if (product == null) return IProductService.ProductActionResult.Missing();

        var image = product.ImagePath;
        _context.Products.Remove(product);
        await _context.SaveChangesAsync();
        _images.Delete(image);

        return IProductService.ProductActionResult.Success(product.Id, product.BrandId);
    }

    // ---- Owner: collections ------------------------------------------------------------

    public async Task<CollectionFormViewModel?> GetCollectionFormAsync(string ownerUserId, int collectionId)
    {
        return await _context.Collections.AsNoTracking()
            .Where(c => c.Id == collectionId && c.Brand!.OwnerId == ownerUserId)
            .Select(c => new CollectionFormViewModel
            {
                Id = c.Id,
                BrandId = c.BrandId,
                BrandName = c.Brand!.Name,
                Name = c.Name,
                Description = c.Description
            }).FirstOrDefaultAsync();
    }

    public async Task<IProductService.ProductActionResult> CreateCollectionAsync(string ownerUserId, CollectionFormViewModel model)
    {
        var brand = await OwnedBrandAsync(ownerUserId, model.BrandId);
        if (brand == null) return IProductService.ProductActionResult.Missing();

        if (await _context.Collections.CountAsync(c => c.BrandId == brand.Id) >= MaxCollectionsPerBrand)
            return IProductService.ProductActionResult.Fail($"A brand can have at most {MaxCollectionsPerBrand} collections.");

        var name = model.Name.Trim();
        if (await CollectionNameTakenAsync(brand.Id, name, excludeId: null))
            return IProductService.ProductActionResult.Fail("This brand already has a collection with that name.");

        var collection = new Collection
        {
            BrandId = brand.Id,
            Name = name,
            Description = Clean(model.Description),
            CreatedAt = DateTime.UtcNow
        };
        _context.Collections.Add(collection);
        await _context.SaveChangesAsync();

        return IProductService.ProductActionResult.Success(collection.Id, brand.Id);
    }

    public async Task<IProductService.ProductActionResult> UpdateCollectionAsync(string ownerUserId, CollectionFormViewModel model)
    {
        var collection = await _context.Collections
            .FirstOrDefaultAsync(c => c.Id == model.Id && c.Brand!.OwnerId == ownerUserId);
        if (collection == null) return IProductService.ProductActionResult.Missing();

        var name = model.Name.Trim();
        if (await CollectionNameTakenAsync(collection.BrandId, name, excludeId: collection.Id))
            return IProductService.ProductActionResult.Fail("This brand already has a collection with that name.");

        collection.Name = name;
        collection.Description = Clean(model.Description);
        await _context.SaveChangesAsync();

        return IProductService.ProductActionResult.Success(collection.Id, collection.BrandId);
    }

    public async Task<IProductService.ProductActionResult> DeleteCollectionAsync(string ownerUserId, int collectionId)
    {
        var collection = await _context.Collections
            .Include(c => c.Products)
            .FirstOrDefaultAsync(c => c.Id == collectionId && c.Brand!.OwnerId == ownerUserId);
        if (collection == null) return IProductService.ProductActionResult.Missing();

        // Products are kept: clear their collection explicitly (the database FK also does SET NULL).
        foreach (var product in collection.Products) product.CollectionId = null;
        _context.Collections.Remove(collection);
        await _context.SaveChangesAsync();

        return IProductService.ProductActionResult.Success(collection.Id, collection.BrandId);
    }

    // ---- Public ------------------------------------------------------------------

    public async Task<BrandCatalogViewModel> GetBrandCatalogAsync(int brandId)
    {
        var products = await CardQuery(_context.Products.Where(p => p.BrandId == brandId))
            .OrderBy(p => p.Name)
            .ToListAsync();
        var collections = await CollectionRowsAsync(brandId);

        // One group per collection (in name order), then the products without a collection.
        var groups = collections
            .Select(c => new CollectionGroupViewModel
            {
                CollectionId = c.Id,
                Name = c.Name,
                Description = c.Description,
                Products = products.Where(p => p.CollectionName == c.Name).ToList()
            })
            .Where(g => g.Products.Count > 0)
            .ToList();

        var ungrouped = products.Where(p => p.CollectionName == null).ToList();
        if (ungrouped.Count > 0)
        {
            groups.Add(new CollectionGroupViewModel
            {
                Name = groups.Count > 0 ? "Other products" : "All products",
                Products = ungrouped
            });
        }

        return new BrandCatalogViewModel
        {
            Groups = groups,
            Collections = collections,
            TotalProducts = products.Count
        };
    }

    public async Task<ProductDetailsViewModel?> GetDetailsAsync(int productId, string? userId)
    {
        var card = await CardQuery(_context.Products.Where(p => p.Id == productId)).FirstOrDefaultAsync();
        if (card == null) return null;

        var meta = await _context.Products.AsNoTracking()
            .Where(p => p.Id == productId)
            .Select(p => new { p.CollectionId, p.Brand!.IsVerified, p.Brand.OwnerId })
            .FirstAsync();

        var more = meta.CollectionId == null
            ? new List<ProductCardViewModel>()
            : await CardQuery(_context.Products.Where(p => p.CollectionId == meta.CollectionId && p.Id != productId))
                .OrderBy(p => p.Name)
                .Take(4)
                .ToListAsync();

        return new ProductDetailsViewModel
        {
            Product = card,
            BrandIsVerified = meta.IsVerified,
            IsOwner = userId != null && meta.OwnerId == userId,
            CollectionId = meta.CollectionId,
            MoreFromCollection = more
        };
    }

    public async Task<ProductBrowseViewModel> BrowseAsync(ProductBrowseFilterViewModel filter, int pageSize = 12)
    {
        var query = _context.Products.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(filter.Keyword))
        {
            var keyword = filter.Keyword.Trim().ToLower();
            query = query.Where(p =>
                p.Name.ToLower().Contains(keyword) ||
                (p.Description != null && p.Description.ToLower().Contains(keyword)) ||
                p.Brand!.Name.ToLower().Contains(keyword));
        }

        if (filter.CategoryId is > 0) query = query.Where(p => p.Brand!.CategoryId == filter.CategoryId);
        if (filter.MinPrice.HasValue) query = query.Where(p => p.Price >= filter.MinPrice.Value);
        if (filter.MaxPrice.HasValue) query = query.Where(p => p.Price <= filter.MaxPrice.Value);

        query = filter.SortBy switch
        {
            "price_asc" => query.OrderBy(p => p.Price).ThenBy(p => p.Name),
            "price_desc" => query.OrderByDescending(p => p.Price).ThenBy(p => p.Name),
            "name" => query.OrderBy(p => p.Name),
            _ => query.OrderByDescending(p => p.CreatedAt).ThenByDescending(p => p.Id)
        };

        var total = await query.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        filter.Page = Math.Clamp(filter.Page, 1, totalPages);

        var items = await CardQuery(query)
            .Skip((filter.Page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new ProductBrowseViewModel
        {
            Filter = filter,
            Categories = await _context.Categories.AsNoTracking()
                .OrderBy(c => c.Name)
                .Select(c => new CategoryOptionViewModel { Id = c.Id, Name = c.Name })
                .ToListAsync(),
            Results = new PagedResult<ProductCardViewModel>
            {
                Items = items,
                TotalCount = total,
                PageNumber = filter.Page,
                PageSize = pageSize
            }
        };
    }

    // ---- Helpers ------------------------------------------------------------------

    private Task<Brand?> OwnedBrandAsync(string ownerUserId, int brandId)
        => _context.Brands.AsNoTracking().FirstOrDefaultAsync(b => b.Id == brandId && b.OwnerId == ownerUserId);

    /// <summary>Checks the collection belongs to the same brand and the image (if any) is valid.</summary>
    private async Task<string?> ValidateProductAsync(ProductFormViewModel model, int brandId)
    {
        if (model.Name.Trim().Length < 2) return "Product name must be at least 2 characters.";
        if (model.Price < 0 || model.Price > 1_000_000) return "Price must be between 0 and 1,000,000.";

        if (model.CollectionId.HasValue &&
            !await _context.Collections.AnyAsync(c => c.Id == model.CollectionId && c.BrandId == brandId))
            return "Please choose one of this brand's collections.";

        if (model.Image != null)
        {
            var imageError = await _images.ValidateAsync(model.Image);
            if (imageError != null) return $"Image: {imageError}";
        }
        return null;
    }

    private Task<bool> CollectionNameTakenAsync(int brandId, string name, int? excludeId)
    {
        var lower = name.ToLower();
        return _context.Collections.AnyAsync(c => c.BrandId == brandId && c.Name.ToLower() == lower
                                                  && (excludeId == null || c.Id != excludeId));
    }

    private Task<List<CollectionRowViewModel>> CollectionRowsAsync(int brandId)
    {
        return _context.Collections.AsNoTracking()
            .Where(c => c.BrandId == brandId)
            .OrderBy(c => c.Name)
            .Select(c => new CollectionRowViewModel
            {
                Id = c.Id,
                Name = c.Name,
                Description = c.Description,
                ProductCount = c.Products.Count
            }).ToListAsync();
    }

    /// <summary>Shared projection from products to cards (translated to one SQL query).</summary>
    private static IQueryable<ProductCardViewModel> CardQuery(IQueryable<Product> products)
    {
        return products.Select(p => new ProductCardViewModel
        {
            Id = p.Id,
            Name = p.Name,
            Description = p.Description,
            Price = p.Price,
            ImagePath = p.ImagePath,
            IsAvailable = p.IsAvailable,
            BrandId = p.BrandId,
            BrandName = p.Brand!.Name,
            CategoryName = p.Brand.Category != null ? p.Brand.Category.Name : "",
            CollectionName = p.Collection != null ? p.Collection.Name : null
        });
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
