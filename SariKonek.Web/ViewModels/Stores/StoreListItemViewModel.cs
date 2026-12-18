namespace SariKonek.Web.ViewModels.Stores;

public sealed class StoreListItemViewModel
{
    public Guid Id { get; init; }
    public string StoreName { get; init; } = string.Empty;
    public string Address { get; init; } = string.Empty;
    public bool IsActive { get; init; }
    public int ProductCount { get; init; }
}