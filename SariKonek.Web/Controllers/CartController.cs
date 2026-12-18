using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SariKonek.Web.Data;
using SariKonek.Web.Models;
using SariKonek.Web.Services;
using SariKonek.Web.Services.Contracts;
using SariKonek.Web.ViewModels.Cart;

namespace SariKonek.Web.Controllers;

[Authorize(Roles = "Customer")]
public sealed class CartController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _users;
    private readonly IOrderService _orders;

    public CartController(
        ApplicationDbContext db,
        UserManager<ApplicationUser> users,
        IOrderService orders)
    {
        _db = db;
        _users = users;
        _orders = orders;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var state = CartSession.Get(HttpContext.Session);
        if (state is null || state.Quantities.Count == 0)
            return View(new CartViewModel());

        var storeIsActive = await _db.Stores
            .AsNoTracking()
            .AnyAsync(
                store => store.Id == state.StoreId && store.IsActive,
                cancellationToken);

        if (!storeIsActive)
        {
            CartSession.Clear(HttpContext.Session);
            TempData["Error"] =
                "The store associated with your cart is no longer available. Your cart has been cleared.";
            return View(new CartViewModel());
        }

        var requestedProductIds = state.Quantities.Keys.ToArray();

        var productsFromDatabase = await _db.Products
            .AsNoTracking()
            .Where(product =>
                product.StoreId == state.StoreId &&
                requestedProductIds.Contains(product.Id))
            .Select(product => new
            {
                product.Id,
                product.Name,
                product.Price,
                product.StockQuantity
            })
            .ToListAsync(cancellationToken);

        var existingProductIds = productsFromDatabase
            .Select(product => product.Id)
            .ToHashSet();

        var removedProductIds = state.Quantities.Keys
            .Where(productId => !existingProductIds.Contains(productId))
            .ToArray();

        foreach (var productId in removedProductIds)
            state.Quantities.Remove(productId);

        if (removedProductIds.Length > 0)
        {
            TempData["Error"] =
                "One or more products are no longer available and were removed from your cart.";
        }

        if (state.Quantities.Count == 0)
        {
            CartSession.Clear(HttpContext.Session);
            return View(new CartViewModel());
        }

        var items = productsFromDatabase
            .Where(product => state.Quantities.ContainsKey(product.Id))
            .Select(product => new CartLineViewModel
            {
                ProductId = product.Id,
                ProductName = product.Name,
                UnitPrice = product.Price,
                AvailableStock = product.StockQuantity,
                Quantity = state.Quantities[product.Id]
            })
            .ToList();

        CartSession.Set(HttpContext.Session, state);

        var storeName = await _db.Stores
            .AsNoTracking()
            .Where(store => store.Id == state.StoreId)
            .Select(store => store.StoreName)
            .SingleOrDefaultAsync(cancellationToken);

        return View(new CartViewModel
        {
            StoreId = state.StoreId,
            StoreName = storeName ?? string.Empty,
            Items = items
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Add(
        AddToCartViewModel model,
        Guid storeId,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Select a valid quantity.";
            return RedirectToAction("Details", "Stores", new { id = storeId });
        }

        var product = await _db.Products
            .AsNoTracking()
            .Where(item => item.Id == model.ProductId &&
                           item.StoreId == storeId &&
                           item.Store != null &&
                           item.Store.IsActive)
            .Select(item => new { item.Id, item.StockQuantity })
            .SingleOrDefaultAsync(cancellationToken);

        if (product is null || product.StockQuantity < model.Quantity)
        {
            TempData["Error"] = "This product is unavailable or the requested quantity exceeds stock.";
            return RedirectToAction("Details", "Stores", new { id = storeId });
        }

        var current = CartSession.Get(HttpContext.Session);
        if (current is not null && current.StoreId != storeId)
        {
            TempData["Error"] = "Your cart contains items from another store. Clear it before shopping at a different store.";
            return RedirectToAction(nameof(Index));
        }

        var quantities = current?.Quantities ?? new Dictionary<Guid, int>();
        quantities.TryGetValue(product.Id, out var existing);
        var requested = (long)existing + model.Quantity;

        if (requested > product.StockQuantity)
        {
            TempData["Error"] = "The requested quantity exceeds current stock.";
            return RedirectToAction("Details", "Stores", new { id = storeId });
        }

        quantities[product.Id] = (int)requested;
        CartSession.Set(HttpContext.Session, new CartSession.CartState(storeId, quantities));

        TempData["Success"] = "Added to cart.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Remove(Guid productId)
    {
        var state = CartSession.Get(HttpContext.Session);
        if (state is not null)
        {
            state.Quantities.Remove(productId);
            if (state.Quantities.Count == 0) CartSession.Clear(HttpContext.Session);
            else CartSession.Set(HttpContext.Session, state);
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateQuantity(Guid productId, int quantity, CancellationToken cancellationToken)
    {
        if (quantity < 1)
        {
            TempData["Error"] = "Quantity must be at least 1.";
            return RedirectToAction(nameof(Index));
        }

        var state = CartSession.Get(HttpContext.Session);
        if (state is null || !state.Quantities.ContainsKey(productId))
        {
            TempData["Error"] = "Item not found in cart.";
            return RedirectToAction(nameof(Index));
        }

        var product = await _db.Products
            .AsNoTracking()
            .Where(item =>
                item.Id == productId &&
                item.StoreId == state.StoreId &&
                item.Store != null &&
                item.Store.IsActive)
            .Select(item => new
            {
                item.Id,
                item.StockQuantity
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (product is null)
        {
            TempData["Error"] = "This product is no longer available.";
            return RedirectToAction(nameof(Index));
        }

        if (quantity > product.StockQuantity)
        {
            TempData["Error"] =
                $"Only {product.StockQuantity} unit(s) are currently available.";
            return RedirectToAction(nameof(Index));
        }

        state.Quantities[productId] = quantity;
        CartSession.Set(HttpContext.Session, state);

        TempData["Success"] = "Cart quantity updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Checkout(CancellationToken cancellationToken)
    {
        var state = CartSession.Get(HttpContext.Session);
        if (state is null || state.Quantities.Count == 0)
        {
            TempData["Error"] = "Your cart is empty.";
            return RedirectToAction(nameof(Index));
        }

        var user = await _users.GetUserAsync(User);
        if (user is null) return Challenge();

        var lines = state.Quantities
            .Select(pair => new OrderLineRequest(pair.Key, pair.Value))
            .ToArray();

        var result = await _orders.PlaceOrderAsync(
            user.Id, state.StoreId, lines, cancellationToken);

        if (!result.Succeeded)
        {
            TempData["Error"] = result.Error ?? "The order could not be placed.";
            return RedirectToAction(nameof(Index));
        }

        CartSession.Clear(HttpContext.Session);
        TempData["Success"] = "Order placed. Payment and pickup are completed in-store.";
        return RedirectToAction("Details", "Orders", new { id = result.Value });
    }
}