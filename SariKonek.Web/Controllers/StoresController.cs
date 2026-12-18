using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SariKonek.Web.Data;
using SariKonek.Web.Models;
using SariKonek.Web.ViewModels.Owner;
using SariKonek.Web.ViewModels.Products;
using SariKonek.Web.ViewModels.Stores;
using SariKonek.Web.Services;

namespace SariKonek.Web.Controllers;

public sealed class StoresController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _users;
    private readonly IStoreQrCodeService _qrCodeService;

    public StoresController(
        ApplicationDbContext db,
        UserManager<ApplicationUser> users,
        IStoreQrCodeService qrCodeService)
    {
        _db = db;
        _users = users;
        _qrCodeService = qrCodeService;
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

    [Authorize(Roles = "StoreOwner")]
    [HttpGet]
    public async Task<IActionResult> QrCode(
        bool download = false,
        CancellationToken cancellationToken = default)
    {
        var owner = await _users.GetUserAsync(User);
        if (owner is null) return Challenge();

        var store = await _db.Stores
            .AsNoTracking()
            .Where(candidate => candidate.OwnerId == owner.Id && candidate.IsActive)
            .Select(candidate => new
            {
                candidate.Id,
                candidate.QRCodeIdentifier
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (store is null) return NotFound("No active store is linked to this owner.");

        var destinationUrl = Url.Action(
            action: nameof(ResolveQr),
            controller: "Stores",
            values: new { identifier = store.QRCodeIdentifier },
            protocol: Request.Scheme);

        if (string.IsNullOrWhiteSpace(destinationUrl))
        {
            return Problem("The store QR destination URL could not be generated.");
        }

        var pngBytes = _qrCodeService.GeneratePng(destinationUrl);
        var fileName = $"sarikonek-store-{store.Id:N}-qr.png";

        // The dashboard <img> request must be inline; the download link requests attachment.
        return download
            ? File(pngBytes, "image/png", fileName)
            : File(pngBytes, "image/png");
    }

    [Authorize(Roles = "Customer")]
    [HttpGet]
    public IActionResult Scan()
    {
        return View();
    }

    [Authorize(Roles = "Customer")]
    [HttpGet]
    public async Task<IActionResult> ResolveQr(
        string? identifier,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(identifier))
        {
            return BadRequest("A store QR identifier is required.");
        }

        var normalizedIdentifier = identifier.Trim();

        var storeId = await _db.Stores
            .AsNoTracking()
            .Where(store => store.IsActive &&
                            store.QRCodeIdentifier == normalizedIdentifier)
            .Select(store => (Guid?)store.Id)
            .SingleOrDefaultAsync(cancellationToken);

        if (storeId is null)
        {
            return NotFound("The QR code does not match an active SariKonek store.");
        }

        return RedirectToAction(
            actionName: "Catalog",
            controllerName: "Products",
            routeValues: new { storeId = storeId.Value });
    }
}