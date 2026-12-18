using SariKonek.Web.Models;
using SariKonek.Web.Services.Contracts;

namespace SariKonek.Web.Services;

public interface IInventoryService
{
    Task<ServiceResult<Product>> CreateProductAsync(
        Guid ownerId,
        Guid storeId,
        string name,
        decimal price,
        int stockQuantity,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<Product>> UpdateProductAsync(
        Guid ownerId,
        Guid productId,
        string name,
        decimal price,
        int stockQuantity,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<bool>> DeleteProductAsync(
        Guid ownerId,
        Guid productId,
        CancellationToken cancellationToken = default);
}