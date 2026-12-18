namespace SariKonek.Web.ViewModels.Cart;

public sealed class CartViewModel
{
    public Guid StoreId { get; init; }
    public string StoreName { get; init; } = string.Empty;
    public IReadOnlyList<CartLineViewModel> Items { get; init; }
        = Array.Empty<CartLineViewModel>();
    public decimal Total => Items.Sum(item => item.LineTotal);
    public bool IsEmpty => Items.Count == 0;
}