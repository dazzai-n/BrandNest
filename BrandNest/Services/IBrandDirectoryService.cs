using BrandNest.ViewModels;

namespace BrandNest.Services;

/// <summary>R1: brand directory and discovery (search, category/verified filters, sorting, pagination).</summary>
public interface IBrandDirectoryService
{
    /// <summary>Builds the directory page for the given filters. Page numbers out of range are clamped.</summary>
    Task<BrandDirectoryViewModel> SearchAsync(BrandDirectoryFilterViewModel filter, int pageSize = 12);
}
