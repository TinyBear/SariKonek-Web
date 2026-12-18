using SariKonek.Web.Models;

namespace SariKonek.Web.ViewModels.Orders;

public sealed class OrderDetailsViewModel
{
    public Guid Id { get; init; }
    public string StoreName { get; init; } = string.Empty;
    public DateTime CreatedAt { get; init; }
    public OrderStatus Status { get; init; }
    public decimal TotalAmount { get; init; }
    public IReadOnlyList<OrderDetailsLineViewModel> Items { get; init; }
        = Array.Empty<OrderDetailsLineViewModel>();
}

public sealed class OrderDetailsLineViewModel
{
    public string ProductName { get; init; } = string.Empty;
    public int Quantity { get; init; }
    public decimal UnitPrice { get; init; }
    public decimal LineTotal => UnitPrice * Quantity;
}