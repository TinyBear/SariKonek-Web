using SariKonek.Web.Services.Contracts;

namespace SariKonek.Web.Services;

public interface IOrderService
{
    Task<ServiceResult<Guid>> PlaceOrderAsync(
        Guid customerId,
        Guid storeId,
        IReadOnlyCollection<OrderLineRequest> items,
        CancellationToken cancellationToken = default);
}