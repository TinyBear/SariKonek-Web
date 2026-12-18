using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SariKonek.Web.Data;
using SariKonek.Web.Models;
using SariKonek.Web.Services;
using SariKonek.Web.ViewModels.Orders;

namespace SariKonek.Web.Controllers;

public sealed class OrdersController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _users;
    private readonly IOrderService _orderService;

    public OrdersController(
        ApplicationDbContext db,
        UserManager<ApplicationUser> users,
        IOrderService orderService)
    {
        _db = db;
        _users = users;
        _orderService = orderService;
    }

    [Authorize(Roles = "Customer")]
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var user = await _users.GetUserAsync(User);
        if (user is null) return Challenge();

        var orders = await _db.Orders
            .AsNoTracking()
            .Where(order => order.CustomerId == user.Id)
            .OrderByDescending(order => order.CreatedAt)
            .Select(order => new OrderHistoryItemViewModel
            {
                Id = order.Id,
                StoreName = order.Store!.StoreName,
                CreatedAt = order.CreatedAt,
                Status = order.Status,
                TotalAmount = order.TotalAmount,
                ItemCount = order.Items.Count
            })
            .ToListAsync(cancellationToken);

        return View(orders);
    }

    [Authorize(Roles = "Customer")]
    [HttpGet]
    public async Task<IActionResult> Details(
        Guid id,
        CancellationToken cancellationToken)
    {
        var user = await _users.GetUserAsync(User);
        if (user is null) return Challenge();

        var order = await _db.Orders
            .AsNoTracking()
            .Where(candidate => candidate.Id == id &&
                                candidate.CustomerId == user.Id)
            .Select(candidate => new OrderDetailsViewModel
            {
                Id = candidate.Id,
                StoreName = candidate.Store!.StoreName,
                CreatedAt = candidate.CreatedAt,
                Status = candidate.Status,
                TotalAmount = candidate.TotalAmount,
                Items = candidate.Items.Select(item => new OrderDetailsLineViewModel
                {
                    ProductName = item.Product!.Name,
                    Quantity = item.Quantity,
                    UnitPrice = item.UnitPrice
                }).ToList()
            })
            .SingleOrDefaultAsync(cancellationToken);

        return order is null ? NotFound() : View(order);
    }

    [Authorize(Roles = "StoreOwner")]
    [HttpGet]
    public async Task<IActionResult> Incoming(CancellationToken cancellationToken)
    {
        var user = await _users.GetUserAsync(User);
        if (user is null) return Challenge();

        var orders = await _db.Orders
            .AsNoTracking()
            .Where(order => order.Store != null &&
                            order.Store.OwnerId == user.Id)
            .OrderByDescending(order => order.CreatedAt)
            .Select(order => new OrderHistoryItemViewModel
            {
                Id = order.Id,
                StoreName = order.Store!.StoreName,
                CreatedAt = order.CreatedAt,
                Status = order.Status,
                TotalAmount = order.TotalAmount,
                ItemCount = order.Items.Count
            })
            .ToListAsync(cancellationToken);

        return View(orders);
    }

    [Authorize(Roles = "StoreOwner")]
    [HttpGet]
    public async Task<IActionResult> Manage(
        Guid id,
        CancellationToken cancellationToken)
    {
        var user = await _users.GetUserAsync(User);
        if (user is null) return Challenge();

        var order = await _db.Orders
            .AsNoTracking()
            .Where(candidate => candidate.Id == id &&
                                candidate.Store != null &&
                                candidate.Store.OwnerId == user.Id)
            .Select(candidate => new OrderDetailsViewModel
            {
                Id = candidate.Id,
                StoreName = candidate.Store!.StoreName,
                CreatedAt = candidate.CreatedAt,
                Status = candidate.Status,
                TotalAmount = candidate.TotalAmount,
                Items = candidate.Items.Select(item => new OrderDetailsLineViewModel
                {
                    ProductName = item.Product!.Name,
                    Quantity = item.Quantity,
                    UnitPrice = item.UnitPrice
                }).ToList()
            })
            .SingleOrDefaultAsync(cancellationToken);

        return order is null ? NotFound() : View(order);
    }

    [Authorize(Roles = "StoreOwner")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStatus(
        UpdateOrderStatusViewModel model,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Choose a valid order status.";
            return RedirectToAction(nameof(Manage), new { id = model.OrderId });
        }

        var user = await _users.GetUserAsync(User);
        if (user is null) return Challenge();

        var result = await _orderService.UpdateStatusAsync(
            user.Id, model.OrderId, model.Status, cancellationToken);

        if (!result.Succeeded)
            TempData["Error"] = result.Error ?? "The order status could not be changed.";
        else
            TempData["Success"] = "Order status updated.";

        return RedirectToAction(nameof(Manage), new { id = model.OrderId });
    }
}