using SariKonek.Web.ViewModels.Products;

namespace SariKonek.Web.ViewModels.Stores;

public sealed class StoreDetailsViewModel
{
    public Guid Id { get; init; }
    public string StoreName { get; init; } = string.Empty;
    public string Address { get; init; } = string.Empty;
    public IReadOnlyList<ProductCatalogItemViewModel> Products { get; init; }
        = Array.Empty<ProductCatalogItemViewModel>();
}