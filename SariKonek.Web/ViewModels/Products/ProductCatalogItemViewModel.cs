namespace SariKonek.Web.ViewModels.Products;

public sealed class ProductCatalogItemViewModel
{
    public Guid Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public decimal Price { get; init; }
    public int StockQuantity { get; init; }
    public bool IsAvailable => StockQuantity > 0;
    public bool IsArchived { get; init; }
}