using SariKonek.Web.Models;

namespace SariKonek.Web.ViewModels.Orders;

public sealed class OrderHistoryItemViewModel
{
    public Guid Id { get; init; }
    public string StoreName { get; init; } = string.Empty;
    public DateTime CreatedAt { get; init; }
    public OrderStatus Status { get; init; }
    public decimal TotalAmount { get; init; }
    public int ItemCount { get; init; }
}