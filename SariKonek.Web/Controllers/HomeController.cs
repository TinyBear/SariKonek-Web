using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SariKonek.Web.Models;

namespace SariKonek.Web.Controllers;

public class HomeController : Controller
{
    public IActionResult Index()
    {
        return View();
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [Authorize(Roles = "Customer")]
    public IActionResult CustomerAccess()
    {
        return Content("Customer role access granted.");
    }

    [Authorize(Roles = "StoreOwner")]
    public IActionResult StoreOwnerAccess()
    {
        return Content("StoreOwner role access granted.");
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
