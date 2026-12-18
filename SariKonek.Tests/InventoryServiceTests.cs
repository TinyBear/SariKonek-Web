using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using SariKonek.Web.Data;
using SariKonek.Web.Models;
using SariKonek.Web.Services;

namespace SariKonek.Tests;

public sealed class InventoryServiceTests
{
    private SqliteConnection _connection = null!;
    private ApplicationDbContext _dbContext = null!;

    [SetUp]
    public async Task SetUp()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        await _connection.OpenAsync();

        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(_connection)
            .Options;

        _dbContext = new ApplicationDbContext(options);

        await _dbContext.Database.EnsureCreatedAsync();
    }

    [TearDown]
    public async Task TearDown()
    {
        await _dbContext.DisposeAsync();
        await _connection.DisposeAsync();
    }

    [Test]
    public async Task CreateProductAsync_WhenOwnerOwnsStore_CreatesProduct()
    {
        var owner = CreateOwner();
        var store = CreateStore(owner);

        await _dbContext.Users.AddAsync(owner);
        await _dbContext.Stores.AddAsync(store);
        await _dbContext.SaveChangesAsync();

        var service = new InventoryService(_dbContext);

        var result = await service.CreateProductAsync(
            owner.Id,
            store.Id,
            "Rice",
            55.00m,
            20);

        Assert.That(result.Succeeded, Is.True);
        Assert.That(result.Value, Is.Not.Null);
        Assert.That(result.Value!.Name, Is.EqualTo("Rice"));
        Assert.That(await _dbContext.Products.CountAsync(), Is.EqualTo(1));
    }

    [Test]
    public async Task CreateProductAsync_WhenStoreBelongsToAnotherOwner_ReturnsFailure()
    {
        var actualOwner = CreateOwner();
        var otherOwner = CreateOwner();
        var store = CreateStore(actualOwner);

        await _dbContext.Users.AddRangeAsync(actualOwner, otherOwner);
        await _dbContext.Stores.AddAsync(store);
        await _dbContext.SaveChangesAsync();

        var service = new InventoryService(_dbContext);

        var result = await service.CreateProductAsync(
            otherOwner.Id,
            store.Id,
            "Rice",
            55.00m,
            20);

        Assert.That(result.Succeeded, Is.False);
        Assert.That(await _dbContext.Products.CountAsync(), Is.Zero);
    }

    [Test]
    public async Task UpdateProductAsync_WhenOwnerOwnsProduct_UpdatesValues()
    {
        var owner = CreateOwner();
        var store = CreateStore(owner);
        var product = CreateProduct(store);

        await _dbContext.Users.AddAsync(owner);
        await _dbContext.Stores.AddAsync(store);
        await _dbContext.Products.AddAsync(product);
        await _dbContext.SaveChangesAsync();

        var service = new InventoryService(_dbContext);

        var result = await service.UpdateProductAsync(
            owner.Id,
            product.Id,
            "Updated Rice",
            60.00m,
            15);

        Assert.That(result.Succeeded, Is.True);

        var updated = await _dbContext.Products
            .SingleAsync(candidate => candidate.Id == product.Id);

        Assert.That(updated.Name, Is.EqualTo("Updated Rice"));
        Assert.That(updated.Price, Is.EqualTo(60.00m));
        Assert.That(updated.StockQuantity, Is.EqualTo(15));
    }

    [Test]
    public async Task DeleteProductAsync_WhenProductHasNoOrderHistory_DeletesProduct()
    {
        var owner = CreateOwner();
        var store = CreateStore(owner);
        var product = CreateProduct(store);

        await _dbContext.Users.AddAsync(owner);
        await _dbContext.Stores.AddAsync(store);
        await _dbContext.Products.AddAsync(product);
        await _dbContext.SaveChangesAsync();

        var service = new InventoryService(_dbContext);

        var result = await service.DeleteProductAsync(
            owner.Id,
            product.Id);

        Assert.That(result.Succeeded, Is.True);
        Assert.That(await _dbContext.Products.CountAsync(), Is.Zero);
    }

    [Test]
    public async Task DeleteProductAsync_WhenProductAppearsInOrderHistory_ReturnsFailureAndKeepsProduct()
    {
        var owner = CreateOwner();
        var store = CreateStore(owner);
        var product = CreateProduct(store);

        var customer = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            UserName = $"customer-{Guid.NewGuid():N}@example.test",
            NormalizedUserName = $"customer-{Guid.NewGuid():N}@example.test".ToUpperInvariant(),
            Email = $"customer-{Guid.NewGuid():N}@example.test",
            NormalizedEmail = $"customer-{Guid.NewGuid():N}@example.test".ToUpperInvariant(),
            FullName = "Test Customer"
        };

        var order = new Order
        {
            Id = Guid.NewGuid(),
            CustomerId = customer.Id,
            StoreId = store.Id,
            Status = OrderStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };

        var orderItem = new OrderItem
        {
            Id = Guid.NewGuid(),
            OrderId = order.Id,
            ProductId = product.Id,
            Quantity = 2,
            UnitPrice = product.Price
        };

        await _dbContext.Users.AddRangeAsync(owner, customer);
        await _dbContext.Stores.AddAsync(store);
        await _dbContext.Products.AddAsync(product);
        await _dbContext.Orders.AddAsync(order);
        await _dbContext.OrderItems.AddAsync(orderItem);
        await _dbContext.SaveChangesAsync();

        var service = new InventoryService(_dbContext);

        var result = await service.DeleteProductAsync(
            owner.Id,
            product.Id);

        Assert.That(result.Succeeded, Is.False);
        Assert.That(await _dbContext.Products.CountAsync(), Is.EqualTo(1));
        Assert.That(await _dbContext.OrderItems.CountAsync(), Is.EqualTo(1));
    }

    [Test]
    public async Task CreateProductAsync_WithInvalidPrice_ReturnsFailure()
    {
        var service = new InventoryService(_dbContext);

        var result = await service.CreateProductAsync(
            Guid.NewGuid(),
            Guid.NewGuid(),
            "Rice",
            0m,
            10);

        Assert.That(result.Succeeded, Is.False);
        Assert.That(result.Error, Does.Contain("price"));
    }

    [Test]
    public async Task CreateProductAsync_WithNegativeStock_ReturnsFailure()
    {
        var service = new InventoryService(_dbContext);

        var result = await service.CreateProductAsync(
            Guid.NewGuid(),
            Guid.NewGuid(),
            "Rice",
            55.00m,
            -1);

        Assert.That(result.Succeeded, Is.False);
        Assert.That(await _dbContext.Products.CountAsync(), Is.Zero);
    }

    [Test]
    public async Task CreateProductAsync_WithBlankName_ReturnsFailure()
    {
        var service = new InventoryService(_dbContext);

        var result = await service.CreateProductAsync(
            Guid.NewGuid(),
            Guid.NewGuid(),
            " ",
            55.00m,
            10);

        Assert.That(result.Succeeded, Is.False);
        Assert.That(await _dbContext.Products.CountAsync(), Is.Zero);
    }

    private static ApplicationUser CreateOwner()
    {
        var email = $"owner-{Guid.NewGuid():N}@example.test";

        return new ApplicationUser
        {
            Id = Guid.NewGuid(),
            UserName = email,
            NormalizedUserName = email.ToUpperInvariant(),
            Email = email,
            NormalizedEmail = email.ToUpperInvariant(),
            FullName = "Test Owner"
        };
    }

    private static Store CreateStore(ApplicationUser owner)
    {
        return new Store
        {
            Id = Guid.NewGuid(),
            OwnerId = owner.Id,
            StoreName = "Test Store",
            QRCodeIdentifier = Guid.NewGuid().ToString("N"),
            Address = "Test Address",
            IsActive = true
        };
    }

    private static Product CreateProduct(Store store)
    {
        return new Product
        {
            Id = Guid.NewGuid(),
            StoreId = store.Id,
            Name = "Rice",
            Price = 55.00m,
            StockQuantity = 20
        };
    }
}