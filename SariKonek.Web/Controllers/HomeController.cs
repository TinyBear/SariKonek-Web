using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SariKonek.Web.Data;
using SariKonek.Web.Models;
using SariKonek.Web.ViewModels.Owner;

namespace SariKonek.Web.Controllers;

public sealed class HomeController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _users;

    public HomeController(
        ApplicationDbContext db,
        UserManager<ApplicationUser> users)
    {
        _db = db;
        _users = users;
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult Index() => View();

    [AllowAnonymous]
    [HttpGet]
    public IActionResult Privacy() => View();

    [Authorize(Roles = "Customer")]
    [HttpGet]
    public IActionResult CustomerAccess()
    {
        return RedirectToAction("Index", "Stores");
    }

    [Authorize(Roles = "StoreOwner")]
    [HttpGet]
    public async Task<IActionResult> StoreOwnerAccess(
        CancellationToken cancellationToken)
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

        return dashboard is null
            ? NotFound("No store is linked to this owner account.")
            : View("StoreOwnerAccess", dashboard);
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    [AllowAnonymous]
    public IActionResult Error()
    {
        return View(new ErrorViewModel
        {
            RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier
        });
    }
}