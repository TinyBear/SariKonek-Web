using System.Data;
using Microsoft.EntityFrameworkCore;
using SariKonek.Web.Data;
using SariKonek.Web.Models;
using SariKonek.Web.Services.Contracts;

namespace SariKonek.Web.Services;

public sealed class InventoryService : IInventoryService
{
    private readonly ApplicationDbContext _dbContext;

    public InventoryService(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<ServiceResult<Product>> CreateProductAsync(
        Guid ownerId,
        Guid storeId,
        string name,
        decimal price,
        int stockQuantity,
        CancellationToken cancellationToken = default)
    {
        var validationError =
            ValidateProductValues(name, price, stockQuantity);

        if (validationError is not null)
        {
            return ServiceResult<Product>.Failure(validationError);
        }

        if (ownerId == Guid.Empty || storeId == Guid.Empty)
        {
            return ServiceResult<Product>.Failure(
                "A valid owner and store are required.");
        }

        await using var transaction =
            await _dbContext.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);

        try
        {
            var store = await _dbContext.Stores
                .SingleOrDefaultAsync(
                    candidate =>
                        candidate.Id == storeId &&
                        candidate.OwnerId == ownerId,
                    cancellationToken);

            if (store is null)
            {
                await transaction.RollbackAsync(cancellationToken);

                return ServiceResult<Product>.Failure(
                    "The store was not found or does not belong to this account.");
            }

            var product = new Product
            {
                StoreId = storeId,
                Name = name.Trim(),
                Price = price,
                StockQuantity = stockQuantity
            };

            _dbContext.Products.Add(product);

            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return ServiceResult<Product>.Success(product);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task<ServiceResult<Product>> UpdateProductAsync(
        Guid ownerId,
        Guid productId,
        string name,
        decimal price,
        int stockQuantity,
        CancellationToken cancellationToken = default)
    {
        var validationError =
            ValidateProductValues(name, price, stockQuantity);

        if (validationError is not null)
        {
            return ServiceResult<Product>.Failure(validationError);
        }

        if (ownerId == Guid.Empty || productId == Guid.Empty)
        {
            return ServiceResult<Product>.Failure(
                "A valid owner and product are required.");
        }

        await using var transaction =
            await _dbContext.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);

        try
        {
            var product = await _dbContext.Products
                .Include(candidate => candidate.Store)
                .SingleOrDefaultAsync(
                    candidate => candidate.Id == productId,
                    cancellationToken);

            if (product?.Store is null ||
                product.Store.OwnerId != ownerId)
            {
                await transaction.RollbackAsync(cancellationToken);

                return ServiceResult<Product>.Failure(
                    "The product was not found or does not belong to this account.");
            }

            product.Name = name.Trim();
            product.Price = price;
            product.StockQuantity = stockQuantity;

            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return ServiceResult<Product>.Success(product);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task<ServiceResult<bool>> DeleteProductAsync(
        Guid ownerId,
        Guid productId,
        CancellationToken cancellationToken = default)
    {
        if (ownerId == Guid.Empty || productId == Guid.Empty)
        {
            return ServiceResult<bool>.Failure(
                "A valid owner and product are required.");
        }

        await using var transaction =
            await _dbContext.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);

        try
        {
            var product = await _dbContext.Products
                .Include(candidate => candidate.Store)
                .SingleOrDefaultAsync(
                    candidate => candidate.Id == productId,
                    cancellationToken);

            if (product?.Store is null ||
                product.Store.OwnerId != ownerId)
            {
                await transaction.RollbackAsync(cancellationToken);

                return ServiceResult<bool>.Failure(
                    "The product was not found or does not belong to this account.");
            }

            var appearsInOrderHistory = await _dbContext.OrderItems
                .AnyAsync(
                    item => item.ProductId == productId,
                    cancellationToken);

            if (appearsInOrderHistory)
            {
                await transaction.RollbackAsync(cancellationToken);

                return ServiceResult<bool>.Failure(
                    "This product cannot be deleted because it is referenced by order history.");
            }

            _dbContext.Products.Remove(product);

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

    private static string? ValidateProductValues(
        string name,
        decimal price,
        int stockQuantity)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return "Product name is required.";
        }

        if (name.Trim().Length > 150)
        {
            return "Product name cannot exceed 150 characters.";
        }

        if (price <= 0 || price > 99_999_999.99m)
        {
            return "Product price must be greater than zero and fit the configured decimal precision.";
        }

        if (stockQuantity < 0)
        {
            return "Stock quantity cannot be negative.";
        }

        return null;
    }
}