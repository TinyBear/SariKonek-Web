namespace SariKonek.Web.ViewModels.Owner;

public sealed class OwnerDashboardViewModel
{
    public Guid StoreId { get; init; }
    public string StoreName { get; init; } = string.Empty;
    public string Address { get; init; } = string.Empty;
    public string QrCodeIdentifier { get; init; } = string.Empty;
    public int ProductCount { get; init; }
    public int PendingOrderCount { get; init; }
    public int CompletedOrderCount { get; init; }
}