namespace SariKonek.Web.ViewModels.Cart;

public sealed class CartLineViewModel
{
    public Guid ProductId { get; init; }
    public string ProductName { get; init; } = string.Empty;
    public decimal UnitPrice { get; init; }
    public int Quantity { get; init; }
    public int AvailableStock { get; init; }
    public decimal LineTotal => UnitPrice * Quantity;
}