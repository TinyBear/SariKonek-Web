using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SariKonek.Web.Data;
using SariKonek.Web.Models;
using SariKonek.Web.ViewModels.Owner;
using SariKonek.Web.ViewModels.Products;
using SariKonek.Web.ViewModels.Stores;

namespace SariKonek.Web.Controllers;

public sealed class StoresController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _users;

    public StoresController(
        ApplicationDbContext db,
        UserManager<ApplicationUser> users)
    {
        _db = db;
        _users = users;
    }

    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var stores = await _db.Stores
            .AsNoTracking()
            .Where(store => store.IsActive)
            .OrderBy(store => store.StoreName)
            .Select(store => new StoreListItemViewModel
            {
                Id = store.Id,
                StoreName = store.StoreName,
                Address = store.Address,
                IsActive = store.IsActive,
                ProductCount = store.Products.Count()
            })
            .ToListAsync(cancellationToken);

        return View(stores);
    }

    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> Details(
        Guid id,
        CancellationToken cancellationToken)
    {
        var store = await _db.Stores
            .AsNoTracking()
            .Where(candidate => candidate.Id == id && candidate.IsActive)
            .Select(candidate => new StoreDetailsViewModel
            {
                Id = candidate.Id,
                StoreName = candidate.StoreName,
                Address = candidate.Address,
                Products = candidate.Products
                    .OrderBy(product => product.Name)
                    .Select(product => new ProductCatalogItemViewModel
                    {
                        Id = product.Id,
                        Name = product.Name,
                        Price = product.Price,
                        StockQuantity = product.StockQuantity
                    })
                    .ToList()
            })
            .SingleOrDefaultAsync(cancellationToken);

        return store is null ? NotFound() : View(store);
    }

    [Authorize(Roles = "StoreOwner")]
    [HttpGet]
    public async Task<IActionResult> Mine(CancellationToken cancellationToken)
    {
        var user = await _users.GetUserAsync(User);
        if (user is null) return Challenge();

        var dashboard = await _db.Stores
            .AsNoTracking()
            .Where(store => store.OwnerId == user.Id)
            .Select(store => new OwnerDashboardViewModel
            {
                StoreId = store.Id,
                StoreName = store.StoreName,
                Address = store.Address,
                QrCodeIdentifier = store.QRCodeIdentifier,
                ProductCount = store.Products.Count(),
                PendingOrderCount = store.Orders.Count(
                    order => order.Status == OrderStatus.Pending),
                CompletedOrderCount = store.Orders.Count(
                    order => order.Status == OrderStatus.Completed)
            })
            .SingleOrDefaultAsync(cancellationToken);

        return dashboard is null ? NotFound("No store is linked to this owner.") : View(dashboard);
    }
}