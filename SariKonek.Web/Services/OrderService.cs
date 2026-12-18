using System.Data;
using Microsoft.EntityFrameworkCore;
using SariKonek.Web.Data;
using SariKonek.Web.Models;
using SariKonek.Web.Services.Contracts;

namespace SariKonek.Web.Services;

public sealed class OrderService : IOrderService
{
    private readonly ApplicationDbContext _dbContext;

    public OrderService(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<ServiceResult<Guid>> PlaceOrderAsync(
        Guid customerId,
        Guid storeId,
        IReadOnlyCollection<OrderLineRequest> items,
        CancellationToken cancellationToken = default)
    {
        if (customerId == Guid.Empty)
        {
            return ServiceResult<Guid>.Failure(
                "A valid customer is required.");
        }

        if (storeId == Guid.Empty)
        {
            return ServiceResult<Guid>.Failure(
                "A valid store is required.");
        }

        if (items is null || items.Count == 0)
        {
            return ServiceResult<Guid>.Failure(
                "The order must contain at least one item.");
        }

        if (items.Any(item =>
                item.ProductId == Guid.Empty || item.Quantity <= 0))
        {
            return ServiceResult<Guid>.Failure(
                "Every order item must have a valid product and a quantity greater than zero.");
        }

        // Combine duplicate product IDs and guard against integer overflow.
        var requestedQuantities = new Dictionary<Guid, int>();

        foreach (var item in items)
        {
            requestedQuantities.TryGetValue(
                item.ProductId,
                out var existingQuantity);

            var combinedQuantity =
                (long)existingQuantity + item.Quantity;

            if (combinedQuantity > int.MaxValue)
            {
                return ServiceResult<Guid>.Failure(
                    "The requested quantity is too large.");
            }

            requestedQuantities[item.ProductId] =
                (int)combinedQuantity;
        }

        // Serializable isolation prevents concurrent order transactions
        // from validating and consuming the same available stock.
        await using var transaction =
            await _dbContext.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);

        try
        {
            var customerExists = await _dbContext.Users
                .AnyAsync(
                    user => user.Id == customerId,
                    cancellationToken);

            if (!customerExists)
            {
                await transaction.RollbackAsync(cancellationToken);

                return ServiceResult<Guid>.Failure(
                    "The customer account could not be found.");
            }

            var storeIsAvailable = await _dbContext.Stores
                .AnyAsync(
                    store =>
                        store.Id == storeId &&
                        store.IsActive,
                    cancellationToken);

            if (!storeIsAvailable)
            {
                await transaction.RollbackAsync(cancellationToken);

                return ServiceResult<Guid>.Failure(
                    "The selected store does not exist or is inactive.");
            }

            var productIds = requestedQuantities.Keys.ToArray();

            // Order by primary key to keep row access order consistent
            // across competing transactions and reduce deadlock risk.
            var products = await _dbContext.Products
                .Where(product =>
                    product.StoreId == storeId &&
                    productIds.Contains(product.Id))
                .OrderBy(product => product.Id)
                .ToListAsync(cancellationToken);

            if (products.Count != requestedQuantities.Count)
            {
                await transaction.RollbackAsync(cancellationToken);

                return ServiceResult<Guid>.Failure(
                    "One or more products do not exist in the selected store.");
            }

            // Archived products must not be included in new orders.
            if (products.Any(product => product.IsArchived))
            {
                await transaction.RollbackAsync(cancellationToken);

                return ServiceResult<Guid>.Failure(
                    "One or more products are no longer available.");
            }

            foreach (var product in products)
            {
                var requestedQuantity =
                    requestedQuantities[product.Id];

                if (product.StockQuantity < requestedQuantity)
                {
                    await transaction.RollbackAsync(cancellationToken);

                    return ServiceResult<Guid>.Failure(
                        $"Insufficient stock for '{product.Name}'. Available: {product.StockQuantity}; requested: {requestedQuantity}.");
                }
            }

            var order = new Order
            {
                CustomerId = customerId,
                StoreId = storeId,
                Status = OrderStatus.Pending,
                CreatedAt = DateTime.UtcNow
            };

            foreach (var product in products)
            {
                var quantity = requestedQuantities[product.Id];

                // Price is read from the database, never from the browser.
                var unitPrice = product.Price;

                product.StockQuantity -= quantity;

                order.Items.Add(new OrderItem
                {
                    ProductId = product.Id,
                    Quantity = quantity,
                    UnitPrice = unitPrice
                });
            }

            order.TotalAmount = order.Items.Sum(
                item => item.UnitPrice * item.Quantity);

            _dbContext.Orders.Add(order);

            // One SaveChanges persists the order, order items, and stock
            // changes inside the same database transaction.
            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return ServiceResult<Guid>.Success(order.Id);
        }
        catch
        {
            // Dispose also rolls back an uncommitted transaction. Explicit
            // rollback makes the intended behavior clear before rethrowing.
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task<ServiceResult<bool>> UpdateStatusAsync(
        Guid ownerId,
        Guid orderId,
        OrderStatus newStatus,
        CancellationToken cancellationToken = default)
    {
        if (ownerId == Guid.Empty || orderId == Guid.Empty)
            return ServiceResult<bool>.Failure("A valid owner and order are required.");

        if (!Enum.IsDefined(newStatus))
            return ServiceResult<bool>.Failure("The selected order status is invalid.");

        await using var transaction =
            await _dbContext.Database.BeginTransactionAsync(
                IsolationLevel.Serializable, cancellationToken);

        try
        {
            var order = await _dbContext.Orders
                .Include(candidate => candidate.Store)
                .SingleOrDefaultAsync(
                    candidate => candidate.Id == orderId,
                    cancellationToken);

            if (order?.Store is null || order.Store.OwnerId != ownerId)
            {
                await transaction.RollbackAsync(cancellationToken);
                return ServiceResult<bool>.Failure(
                    "The order was not found or does not belong to this store.");
            }

            var allowed = order.Status switch
            {
                OrderStatus.Pending =>
                    newStatus is OrderStatus.Processing or OrderStatus.Cancelled,
                OrderStatus.Processing =>
                    newStatus is OrderStatus.ReadyForPickup or OrderStatus.Cancelled,
                OrderStatus.ReadyForPickup =>
                    newStatus is OrderStatus.Completed,
                _ => false
            };

            if (!allowed)
            {
                await transaction.RollbackAsync(cancellationToken);
                return ServiceResult<bool>.Failure(
                    $"The order cannot move from {order.Status} to {newStatus}.");
            }

            order.Status = newStatus;
            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return ServiceResult<bool>.Success(true);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }
}