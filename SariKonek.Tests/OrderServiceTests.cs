using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using SariKonek.Web.Data;
using SariKonek.Web.Models;
using SariKonek.Web.Services;
using SariKonek.Web.Services.Contracts;

namespace SariKonek.Tests;

public sealed class OrderServiceTests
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
    public async Task PlaceOrderAsync_WithValidItems_CreatesOrderAndDeductsStock()
    {
        var customer = CreateCustomer();
        var store = CreateStore(customer);
        var product = CreateProduct(store, price: 25.50m, stock: 10);

        await _dbContext.Users.AddAsync(customer);
        await _dbContext.Stores.AddAsync(store);
        await _dbContext.Products.AddAsync(product);
        await _dbContext.SaveChangesAsync();

        var service = new OrderService(_dbContext);

        var result = await service.PlaceOrderAsync(
            customer.Id,
            store.Id,
            new[]
            {
                new OrderLineRequest(product.Id, 2)
            });

        Assert.That(result.Succeeded, Is.True);
        Assert.That(result.Value, Is.Not.EqualTo(Guid.Empty));

        var savedOrder = await _dbContext.Orders
            .Include(order => order.Items)
            .SingleAsync();

        var updatedProduct = await _dbContext.Products
            .SingleAsync(candidate => candidate.Id == product.Id);

        Assert.That(savedOrder.CustomerId, Is.EqualTo(customer.Id));
        Assert.That(savedOrder.StoreId, Is.EqualTo(store.Id));
        Assert.That(savedOrder.Status, Is.EqualTo(OrderStatus.Pending));
        Assert.That(savedOrder.TotalAmount, Is.EqualTo(51.00m));
        Assert.That(savedOrder.Items, Has.Count.EqualTo(1));
        Assert.That(savedOrder.Items.Single().UnitPrice, Is.EqualTo(25.50m));
        Assert.That(savedOrder.Items.Single().Quantity, Is.EqualTo(2));
        Assert.That(updatedProduct.StockQuantity, Is.EqualTo(8));
    }

    [Test]
    public async Task PlaceOrderAsync_WithInsufficientStock_CreatesNoOrderAndDoesNotDeductStock()
    {
        var customer = CreateCustomer();
        var store = CreateStore(customer);
        var product = CreateProduct(store, price: 10.00m, stock: 1);

        await _dbContext.Users.AddAsync(customer);
        await _dbContext.Stores.AddAsync(store);
        await _dbContext.Products.AddAsync(product);
        await _dbContext.SaveChangesAsync();

        var service = new OrderService(_dbContext);

        var result = await service.PlaceOrderAsync(
            customer.Id,
            store.Id,
            new[]
            {
                new OrderLineRequest(product.Id, 2)
            });

        Assert.That(result.Succeeded, Is.False);
        Assert.That(result.Error, Does.Contain("Insufficient stock"));

        Assert.That(await _dbContext.Orders.CountAsync(), Is.Zero);

        var unchangedProduct = await _dbContext.Products
            .SingleAsync(candidate => candidate.Id == product.Id);

        Assert.That(unchangedProduct.StockQuantity, Is.EqualTo(1));
    }

    [Test]
    public async Task PlaceOrderAsync_WithProductFromAnotherStore_CreatesNoOrder()
    {
        var customer = CreateCustomer();
        var selectedStore = CreateStore(customer);
        var otherStore = new Store
        {
            OwnerId = customer.Id,
            StoreName = "Other Store",
            Address = "Other Address"
        };

        var product = CreateProduct(otherStore, price: 12.00m, stock: 5);

        await _dbContext.Users.AddAsync(customer);
        await _dbContext.Stores.AddRangeAsync(selectedStore, otherStore);
        await _dbContext.Products.AddAsync(product);
        await _dbContext.SaveChangesAsync();

        var service = new OrderService(_dbContext);

        var result = await service.PlaceOrderAsync(
            customer.Id,
            selectedStore.Id,
            new[]
            {
                new OrderLineRequest(product.Id, 1)
            });

        Assert.That(result.Succeeded, Is.False);
        Assert.That(result.Error, Does.Contain("do not exist"));

        Assert.That(await _dbContext.Orders.CountAsync(), Is.Zero);

        var unchangedProduct = await _dbContext.Products
            .SingleAsync(candidate => candidate.Id == product.Id);

        Assert.That(unchangedProduct.StockQuantity, Is.EqualTo(5));
    }

    [Test]
    public async Task PlaceOrderAsync_WithRepeatedProductLines_CombinesQuantities()
    {
        var customer = CreateCustomer();
        var store = CreateStore(customer);
        var product = CreateProduct(store, price: 5.00m, stock: 10);

        await _dbContext.Users.AddAsync(customer);
        await _dbContext.Stores.AddAsync(store);
        await _dbContext.Products.AddAsync(product);
        await _dbContext.SaveChangesAsync();

        var service = new OrderService(_dbContext);

        var result = await service.PlaceOrderAsync(
            customer.Id,
            store.Id,
            new[]
            {
                new OrderLineRequest(product.Id, 2),
                new OrderLineRequest(product.Id, 3)
            });

        Assert.That(result.Succeeded, Is.True);

        var order = await _dbContext.Orders
            .Include(candidate => candidate.Items)
            .SingleAsync();

        var updatedProduct = await _dbContext.Products
            .SingleAsync(candidate => candidate.Id == product.Id);

        Assert.That(order.Items, Has.Count.EqualTo(1));
        Assert.That(order.Items.Single().Quantity, Is.EqualTo(5));
        Assert.That(order.TotalAmount, Is.EqualTo(25.00m));
        Assert.That(updatedProduct.StockQuantity, Is.EqualTo(5));
    }

    [Test]
    public async Task PlaceOrderAsync_WithEmptyItems_ReturnsFailure()
    {
        var service = new OrderService(_dbContext);

        var result = await service.PlaceOrderAsync(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Array.Empty<OrderLineRequest>());

        Assert.That(result.Succeeded, Is.False);
        Assert.That(result.Error, Does.Contain("at least one item"));
        Assert.That(await _dbContext.Orders.CountAsync(), Is.Zero);
    }

    [TestCase(0)]
[TestCase(-1)]
public async Task PlaceOrderAsync_WithNonPositiveQuantity_ReturnsFailure(int quantity)
{
    var service = new OrderService(_dbContext);

    var result = await service.PlaceOrderAsync(
        Guid.NewGuid(),
        Guid.NewGuid(),
        new[] { new OrderLineRequest(Guid.NewGuid(), quantity) });

    Assert.That(result.Succeeded, Is.False);
    Assert.That(result.Error, Does.Contain("quantity"));
    Assert.That(await _dbContext.Orders.CountAsync(), Is.Zero);
}

[Test]
public async Task PlaceOrderAsync_WithUnknownProduct_ReturnsFailureAndCreatesNoOrder()
{
    var customer = CreateCustomer();
    var store = CreateStore(customer);
    var product = CreateProduct(store, price: 15.00m, stock: 5);

    await _dbContext.Users.AddAsync(customer);
    await _dbContext.Stores.AddAsync(store);
    await _dbContext.Products.AddAsync(product);
    await _dbContext.SaveChangesAsync();

    var service = new OrderService(_dbContext);

    var result = await service.PlaceOrderAsync(
        customer.Id,
        store.Id,
        new[] { new OrderLineRequest(Guid.NewGuid(), 1) });

    Assert.That(result.Succeeded, Is.False);
    Assert.That(await _dbContext.Orders.CountAsync(), Is.Zero);

    var unchangedProduct = await _dbContext.Products
        .SingleAsync(p => p.Id == product.Id);

    Assert.That(unchangedProduct.StockQuantity, Is.EqualTo(5));
}

[Test]
public async Task PlaceOrderAsync_WithEmptyProductId_ReturnsFailure()
{
    var service = new OrderService(_dbContext);

    var result = await service.PlaceOrderAsync(
        Guid.NewGuid(),
        Guid.NewGuid(),
        new[] { new OrderLineRequest(Guid.Empty, 1) });

    Assert.That(result.Succeeded, Is.False);
    Assert.That(result.Error, Does.Contain("product"));
    Assert.That(await _dbContext.Orders.CountAsync(), Is.Zero);
}

[Test]
public async Task PlaceOrderAsync_WhenDuplicateQuantitiesOverflow_ReturnsFailure()
{
    var customer = CreateCustomer();
    var store = CreateStore(customer);
    var product = CreateProduct(store, price: 5.00m, stock: 10);

    await _dbContext.Users.AddAsync(customer);
    await _dbContext.Stores.AddAsync(store);
    await _dbContext.Products.AddAsync(product);
    await _dbContext.SaveChangesAsync();

    var service = new OrderService(_dbContext);

    var result = await service.PlaceOrderAsync(
        customer.Id,
        store.Id,
        new[]
        {
            new OrderLineRequest(product.Id, int.MaxValue),
            new OrderLineRequest(product.Id, 1)
        });

    Assert.That(result.Succeeded, Is.False);
    Assert.That(result.Error, Does.Contain("quantity"));
    Assert.That(await _dbContext.Orders.CountAsync(), Is.Zero);
}

[Test]
public async Task PlaceOrderAsync_WithUnknownCustomer_ReturnsFailureAndCreatesNoOrder()
{
    var customer = CreateCustomer();
    var store = CreateStore(customer);
    var product = CreateProduct(store, price: 15.00m, stock: 5);

    await _dbContext.Users.AddAsync(customer);
    await _dbContext.Stores.AddAsync(store);
    await _dbContext.Products.AddAsync(product);
    await _dbContext.SaveChangesAsync();

    var service = new OrderService(_dbContext);

    var result = await service.PlaceOrderAsync(
        Guid.NewGuid(), // unpersisted/unknown customer ID
        store.Id,
        new[] { new OrderLineRequest(product.Id, 1) });

    Assert.That(result.Succeeded, Is.False);
    Assert.That(await _dbContext.Orders.CountAsync(), Is.Zero);

    var unchangedProduct = await _dbContext.Products
        .SingleAsync(p => p.Id == product.Id);

    Assert.That(unchangedProduct.StockQuantity, Is.EqualTo(5));
}

[Test]
public async Task PlaceOrderAsync_WithInactiveStore_ReturnsFailureAndDoesNotCreateOrder()
{
    var customer = CreateCustomer();
    var store = CreateStore(customer);

    // Simulate a store that has been deactivated.
    store.IsActive = false;

    var product = CreateProduct(store, price: 15.00m, stock: 5);

    await _dbContext.Users.AddAsync(customer);
    await _dbContext.Stores.AddAsync(store);
    await _dbContext.Products.AddAsync(product);
    await _dbContext.SaveChangesAsync();

    var service = new OrderService(_dbContext);
    var result = await service.PlaceOrderAsync(
        customer.Id,
        store.Id,
        new[] { new OrderLineRequest(product.Id, 1) });

    Assert.That(result.Succeeded, Is.False);
    Assert.That(result.Error, Does.Contain("inactive"));
    Assert.That(await _dbContext.Orders.CountAsync(), Is.Zero);

    var unchangedProduct = await _dbContext.Products
        .SingleAsync(candidate => candidate.Id == product.Id);
    Assert.That(unchangedProduct.StockQuantity, Is.EqualTo(5));
}

[Test]
public async Task PlaceOrderAsync_WithArchivedProduct_ReturnsFailureAndDoesNotDeductStock()
{
    var customer = CreateCustomer();
    var store = CreateStore(customer);
    var product = CreateProduct(store, price: 15.00m, stock: 5);

    product.IsArchived = true;

    await _dbContext.Users.AddAsync(customer);
    await _dbContext.Stores.AddAsync(store);
    await _dbContext.Products.AddAsync(product);
    await _dbContext.SaveChangesAsync();

    var service = new OrderService(_dbContext);

    var result = await service.PlaceOrderAsync(
        customer.Id,
        store.Id,
        new[] { new OrderLineRequest(product.Id, 1) });

    Assert.That(result.Succeeded, Is.False);
    Assert.That(result.Error, Does.Contain("no longer available"));
    Assert.That(await _dbContext.Orders.CountAsync(), Is.Zero);

    var unchangedProduct = await _dbContext.Products
        .SingleAsync(p => p.Id == product.Id);

    Assert.That(unchangedProduct.StockQuantity, Is.EqualTo(5));
    Assert.That(unchangedProduct.IsArchived, Is.True);
}

[Test]
public async Task PlaceOrderAsync_UsesCurrentDatabasePrice()
{
    var customer = CreateCustomer();
    var store = CreateStore(customer);
    var product = CreateProduct(store, price: 10.00m, stock: 5);

    await _dbContext.Users.AddAsync(customer);
    await _dbContext.Stores.AddAsync(store);
    await _dbContext.Products.AddAsync(product);
    await _dbContext.SaveChangesAsync();

    product.Price = 12.50m;
    await _dbContext.SaveChangesAsync();

    var service = new OrderService(_dbContext);
    var result = await service.PlaceOrderAsync(
        customer.Id,
        store.Id,
        new[] { new OrderLineRequest(product.Id, 2) });

    Assert.That(result.Succeeded, Is.True);

    var order = await _dbContext.Orders
        .Include(candidate => candidate.Items)
        .SingleAsync();

    Assert.That(order.TotalAmount, Is.EqualTo(25.00m));
    Assert.That(order.Items.Single().UnitPrice, Is.EqualTo(12.50m));
}

[Test]
public async Task UpdateStatusAsync_WhenOwnerAdvancesPendingToProcessing_Succeeds()
{
    var owner = CreateOwner();
    var store = CreateStore(owner);
    var customer = CreateCustomer();
    var product = CreateProduct(store, price: 15.00m, stock: 5);
        var order = new Order
        {
            Id = Guid.NewGuid(),
            CustomerId = customer.Id,
            StoreId = store.Id,
            Status = OrderStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };

        await _dbContext.Users.AddRangeAsync(owner, customer);
    await _dbContext.Stores.AddAsync(store);
    await _dbContext.Products.AddAsync(product);
    await _dbContext.Orders.AddAsync(order);
    await _dbContext.SaveChangesAsync();

    var service = new OrderService(_dbContext);

    var result = await service.UpdateStatusAsync(
        owner.Id,
        order.Id,
        OrderStatus.Processing);

    Assert.That(result.Succeeded, Is.True);
    var updatedOrder = await _dbContext.Orders
        .SingleAsync(candidate => candidate.Id == order.Id);
    Assert.That(updatedOrder.Status, Is.EqualTo(OrderStatus.Processing));
}

[Test]
public async Task UpdateStatusAsync_WhenAnotherOwnerAttemptsUpdate_ReturnsFailure()
{
    var actualOwner = CreateOwner();
    var otherOwner = CreateOwner();
    var store = CreateStore(actualOwner);
    var customer = CreateCustomer();
    var product = CreateProduct(store, price: 15.00m, stock: 5);
        var order = new Order
        {
            Id = Guid.NewGuid(),
            CustomerId = customer.Id,
            StoreId = store.Id,
            Status = OrderStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };

        await _dbContext.Users.AddRangeAsync(actualOwner, otherOwner, customer);
    await _dbContext.Stores.AddAsync(store);
    await _dbContext.Products.AddAsync(product);
    await _dbContext.Orders.AddAsync(order);
    await _dbContext.SaveChangesAsync();

    var service = new OrderService(_dbContext);

    var result = await service.UpdateStatusAsync(
        otherOwner.Id,
        order.Id,
        OrderStatus.Processing);

    Assert.That(result.Succeeded, Is.False);
    Assert.That(result.Error, Does.Contain("does not belong to this store"));

    var unchangedOrder = await _dbContext.Orders
        .SingleAsync(candidate => candidate.Id == order.Id);
    Assert.That(unchangedOrder.Status, Is.EqualTo(OrderStatus.Pending));
}

[Test]
public async Task UpdateStatusAsync_WhenTransitionSkipsAllowedState_ReturnsFailure()
{
    var owner = CreateOwner();
    var store = CreateStore(owner);
    var customer = CreateCustomer();
    var product = CreateProduct(store, price: 15.00m, stock: 5);
        var order = new Order
        {
            Id = Guid.NewGuid(),
            CustomerId = customer.Id,
            StoreId = store.Id,
            Status = OrderStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };

        await _dbContext.Users.AddRangeAsync(owner, customer);
    await _dbContext.Stores.AddAsync(store);
    await _dbContext.Products.AddAsync(product);
    await _dbContext.Orders.AddAsync(order);
    await _dbContext.SaveChangesAsync();

    var service = new OrderService(_dbContext);

    var result = await service.UpdateStatusAsync(
        owner.Id,
        order.Id,
        OrderStatus.Completed);

    Assert.That(result.Succeeded, Is.False);
    Assert.That(result.Error, Does.Contain("cannot move from Pending to Completed"));

    var unchangedOrder = await _dbContext.Orders
        .SingleAsync(candidate => candidate.Id == order.Id);
    Assert.That(unchangedOrder.Status, Is.EqualTo(OrderStatus.Pending));
}

[Test]
public async Task UpdateStatusAsync_WhenStatusValueIsUndefined_ReturnsFailure()
{
    var owner = CreateOwner();
    var store = CreateStore(owner);
    var customer = CreateCustomer();
    var product = CreateProduct(store, price: 15.00m, stock: 5);
        var order = new Order
        {
            Id = Guid.NewGuid(),
            CustomerId = customer.Id,
            StoreId = store.Id,
            Status = OrderStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };

        await _dbContext.Users.AddRangeAsync(owner, customer);
    await _dbContext.Stores.AddAsync(store);
    await _dbContext.Products.AddAsync(product);
    await _dbContext.Orders.AddAsync(order);
    await _dbContext.SaveChangesAsync();

    var service = new OrderService(_dbContext);

    var result = await service.UpdateStatusAsync(
        owner.Id,
        order.Id,
        (OrderStatus)99);

    Assert.That(result.Succeeded, Is.False);
    Assert.That(result.Error, Does.Contain("invalid"));

    var unchangedOrder = await _dbContext.Orders
        .SingleAsync(candidate => candidate.Id == order.Id);
    Assert.That(unchangedOrder.Status, Is.EqualTo(OrderStatus.Pending));
}

private static ApplicationUser CreateCustomer()
    {
        var email = $"customer-{Guid.NewGuid():N}@example.test";

        return new ApplicationUser
        {
            Id = Guid.NewGuid(),
            UserName = email,
            NormalizedUserName = email.ToUpperInvariant(),
            Email = email,
            NormalizedEmail = email.ToUpperInvariant(),
            FullName = "Test Customer"
        };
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

    [Test]
public async Task PlaceOrderAsync_WithArchivedProduct_ReturnsFailureAndDoesNotCreateOrder()
{
    var customer = CreateCustomer();
    var store = CreateStore(customer);
    var product = CreateProduct(store, price: 15.00m, stock: 5);

    product.IsArchived = true;

    await _dbContext.Users.AddAsync(customer);
    await _dbContext.Stores.AddAsync(store);
    await _dbContext.Products.AddAsync(product);
    await _dbContext.SaveChangesAsync();

    var service = new OrderService(_dbContext);

    var result = await service.PlaceOrderAsync(
        customer.Id,
        store.Id,
        new[] { new OrderLineRequest(product.Id, 1) });

    Assert.That(result.Succeeded, Is.False);
    Assert.That(await _dbContext.Orders.CountAsync(), Is.Zero);

    var unchangedProduct = await _dbContext.Products
        .SingleAsync(p => p.Id == product.Id);

    Assert.That(unchangedProduct.StockQuantity, Is.EqualTo(5));
    Assert.That(unchangedProduct.IsArchived, Is.True);
}

private static Product CreateProduct(
    Store store,
    decimal price,
    int stock)
{
    return new Product
    {
        Id = Guid.NewGuid(),
        StoreId = store.Id,
        Name = "Test Product",
        Price = price,
        StockQuantity = stock
    };
}
}