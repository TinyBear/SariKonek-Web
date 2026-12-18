using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SariKonek.Web.Data;
using SariKonek.Web.Models;
using SariKonek.Web.Services;
using SariKonek.Web.ViewModels.Products;

namespace SariKonek.Web.Controllers;

public sealed class ProductsController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _users;
    private readonly IInventoryService _inventory;

    public ProductsController(
        ApplicationDbContext db,
        UserManager<ApplicationUser> users,
        IInventoryService inventory)
    {
        _db = db;
        _users = users;
        _inventory = inventory;
    }

    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> Catalog(
        Guid storeId,
        string? search,
        CancellationToken cancellationToken)
    {
        var storeExists = await _db.Stores.AnyAsync(
            store => store.Id == storeId && store.IsActive,
            cancellationToken);

        if (!storeExists) return NotFound();

        var query = _db.Products
            .AsNoTracking()
            .Where(product => product.StoreId == storeId && !product.IsArchived);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(product => product.Name.Contains(term));
        }

        var products = await query
            .OrderBy(product => product.Name)
            .Select(product => new ProductCatalogItemViewModel
            {
                Id = product.Id,
                Name = product.Name,
                Price = product.Price,
                StockQuantity = product.StockQuantity
            })
            .ToListAsync(cancellationToken);

        ViewBag.StoreId = storeId;
        ViewBag.Search = search;
        return View(products);
    }

    [Authorize(Roles = "StoreOwner")]
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var owner = await _users.GetUserAsync(User);
        if (owner is null) return Challenge();

        var products = await _db.Products
            .AsNoTracking()
            .Where(product => product.Store != null &&
                      product.Store.OwnerId == owner.Id &&
                      !product.IsArchived)
            .OrderBy(product => product.Name)
            .Select(product => new ProductCatalogItemViewModel
            {
                Id = product.Id,
                Name = product.Name,
                Price = product.Price,
                StockQuantity = product.StockQuantity,
                IsArchived = product.IsArchived
            })
            .ToListAsync(cancellationToken);

        return View(products);
    }

    [Authorize(Roles = "StoreOwner")]
    [HttpGet]
    public IActionResult Create() => View(new ProductFormViewModel());

    [Authorize(Roles = "StoreOwner")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        ProductFormViewModel model,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return View(model);

        var user = await _users.GetUserAsync(User);
        if (user is null) return Challenge();

        var storeId = await _db.Stores
            .Where(store => store.OwnerId == user.Id)
            .Select(store => (Guid?)store.Id)
            .SingleOrDefaultAsync(cancellationToken);

        if (storeId is null) return NotFound("No store is linked to this account.");

        var result = await _inventory.CreateProductAsync(
            user.Id, storeId.Value, model.Name, model.Price,
            model.StockQuantity, cancellationToken);

        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Error ?? "Product could not be created.");
            return View(model);
        }

        TempData["Success"] = "Product created.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "StoreOwner")]
    [HttpGet]
    public async Task<IActionResult> Edit(
        Guid id,
        CancellationToken cancellationToken)
    {
        var ownerId = _users.GetUserId(User);
        if (!Guid.TryParse(ownerId, out var parsedOwnerId)) return Challenge();

        var product = await _db.Products
            .AsNoTracking()
            .Where(item => item.Id == id && item.Store != null &&
                           item.Store.OwnerId == parsedOwnerId)
            .Select(item => new ProductFormViewModel
            {
                ProductId = item.Id,
                Name = item.Name,
                Price = item.Price,
                StockQuantity = item.StockQuantity
            })
            .SingleOrDefaultAsync(cancellationToken);

        return product is null ? NotFound() : View(product);
    }

    [Authorize(Roles = "StoreOwner")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        Guid id,
        ProductFormViewModel model,
        CancellationToken cancellationToken)
    {
        if (id != model.ProductId) return BadRequest();
        if (!ModelState.IsValid) return View(model);

        var user = await _users.GetUserAsync(User);
        if (user is null) return Challenge();

        var result = await _inventory.UpdateProductAsync(
            user.Id, id, model.Name, model.Price,
            model.StockQuantity, cancellationToken);

        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Error ?? "Product could not be updated.");
            return View(model);
        }

        TempData["Success"] = "Product updated.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "StoreOwner")]
    [HttpGet]
    public async Task<IActionResult> Delete(
        Guid id,
        CancellationToken cancellationToken)
    {
        var ownerId = _users.GetUserId(User);
        if (!Guid.TryParse(ownerId, out var parsedOwnerId)) return Challenge();

        var product = await _db.Products
            .AsNoTracking()
            .Where(item => item.Id == id && item.Store != null &&
                           item.Store.OwnerId == parsedOwnerId)
            .Select(item => new ProductCatalogItemViewModel
            {
                Id = item.Id,
                Name = item.Name,
                Price = item.Price,
                StockQuantity = item.StockQuantity
            })
            .SingleOrDefaultAsync(cancellationToken);

        return product is null ? NotFound() : View(product);
    }

    [Authorize(Roles = "StoreOwner")]
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(
        Guid id,
        CancellationToken cancellationToken)
    {
        var user = await _users.GetUserAsync(User);
        if (user is null) return Challenge();

        var product = await _db.Products
            .Include(p => p.Store)
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

        if (product == null)
        {
            return NotFound();
        }

        // Verify that the signed-in owner owns this product's store.
        if (product.Store is null || product.Store.OwnerId != user.Id)
        {
            return Forbid();
        }

        // Archive instead of deleting the product row.
        product.IsArchived = true;

        await _db.SaveChangesAsync();

        TempData["SuccessMessage"] =
            "Product archived successfully. Existing order history has been preserved.";

        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "StoreOwner")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Restore(Guid id)
    {
        var product = await _db.Products
            .Include(p => p.Store)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (product == null)
        {
            return NotFound();
        }

        if (product.Store is null ||
            !Guid.TryParse(_users.GetUserId(User), out var ownerId) ||
            product.Store.OwnerId != ownerId)
        {
            return Forbid();
        }

        product.IsArchived = false;

        await _db.SaveChangesAsync();

        TempData["SuccessMessage"] = "Product restored successfully.";

        return RedirectToAction(nameof(Index));
    }
}