using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SariKonek.Web.Data;
using SariKonek.Web.Models;
using SariKonek.Web.ViewModels.Account;

namespace SariKonek.Web.Controllers;

public class AccountController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly ApplicationDbContext _dbContext;
    private readonly ILogger<AccountController> _logger;

    public AccountController(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        ApplicationDbContext dbContext,
        ILogger<AccountController> logger)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _dbContext = dbContext;
        _logger = logger;
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return await RedirectToRoleHomeAsync();
        }

        return View(new LoginViewModel
        {
            ReturnUrl = returnUrl
        });
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var email = model.Email.Trim();

        var result = await _signInManager.PasswordSignInAsync(
            email,
            model.Password,
            model.RememberMe,
            lockoutOnFailure: true);

        if (result.Succeeded)
        {
            _logger.LogInformation("A user signed in.");

            if (!string.IsNullOrWhiteSpace(model.ReturnUrl)
                && Url.IsLocalUrl(model.ReturnUrl))
            {
                return Redirect(model.ReturnUrl);
            }

            var signedInUser = await _userManager.FindByEmailAsync(email);
            return await RedirectToRoleHomeAsync(signedInUser);
        }

        if (result.IsLockedOut)
        {
            ModelState.AddModelError(
                string.Empty,
                "This account is temporarily locked. Please try again later.");
        }
        else
        {
            // Do not reveal whether the email address exists.
            ModelState.AddModelError(
                string.Empty,
                "Invalid email address or password.");
        }

        return View(model);
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> Register()
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return await RedirectToRoleHomeAsync();
        }

        return View(new RegisterViewModel());
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var email = model.Email.Trim();

        if (model.AccountType != "Customer"
            && model.AccountType != "StoreOwner")
        {
            ModelState.AddModelError(
                nameof(model.AccountType),
                "Select a valid account type.");

            return View(model);
        }

        if (model.AccountType == "StoreOwner"
            && (string.IsNullOrWhiteSpace(model.StoreName)
                || string.IsNullOrWhiteSpace(model.StoreAddress)))
        {
            ModelState.AddModelError(
                string.Empty,
                "Store Name and Store Address are required for a Store account.");

            return View(model);
        }

        var roleName = model.AccountType;
        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FullName = $"{model.FirstName.Trim()} {model.LastName.Trim()}",
            EmailConfirmed = false
        };

        await using var transaction =
            await _dbContext.Database.BeginTransactionAsync();

        try
        {
            var createUserResult =
                await _userManager.CreateAsync(user, model.Password);

            if (!createUserResult.Succeeded)
            {
                await transaction.RollbackAsync();
                AddIdentityErrors(createUserResult);
                return View(model);
            }

            var addRoleResult =
                await _userManager.AddToRoleAsync(user, roleName);

            if (!addRoleResult.Succeeded)
            {
                await transaction.RollbackAsync();
                AddIdentityErrors(addRoleResult);
                return View(model);
            }

            if (roleName == "StoreOwner")
            {
                var store = new Store
                {
                    OwnerId = user.Id,
                    StoreName = model.StoreName!.Trim(),
                    Address = model.StoreAddress!.Trim(),
                    QRCodeIdentifier = Guid.NewGuid().ToString("N"),
                    IsActive = true
                };

                _dbContext.Stores.Add(store);
                await _dbContext.SaveChangesAsync();
            }

            await transaction.CommitAsync();
        }
        catch (DbUpdateException exception)
        {
            await transaction.RollbackAsync();

            _logger.LogError(
                exception,
                "Database error while registering an account.");

            ModelState.AddModelError(
                string.Empty,
                "Registration could not be completed. Please review your details and try again.");

            return View(model);
        }
        catch (Exception exception)
        {
            await transaction.RollbackAsync();

            _logger.LogError(
                exception,
                "Unexpected error while registering an account.");

            ModelState.AddModelError(
                string.Empty,
                "An unexpected error occurred. Please try again.");

            return View(model);
        }

        // Sign in only after the database transaction has committed.
        await _signInManager.SignInAsync(user, isPersistent: false);

        _logger.LogInformation(
            "A new {AccountType} account was registered.",
            roleName);

        return roleName == "StoreOwner"
            ? RedirectToAction("StoreOwnerAccess", "Home")
            : RedirectToAction("CustomerAccess", "Home");
    }

    [HttpGet]
    [Authorize]
    public async Task<IActionResult> Profile()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Challenge();

        return View(new ProfileViewModel
        {
            FullName = user.FullName,
            Email = user.Email ?? string.Empty
        });
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Profile(ProfileViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Challenge();

        var email = model.Email.Trim();
        var existing = await _userManager.FindByEmailAsync(email);

        if (existing is not null && existing.Id != user.Id)
        {
            ModelState.AddModelError(
                nameof(model.Email), "That email address is already in use.");
            return View(model);
        }

        user.FullName = model.FullName.Trim();

        if (!string.Equals(user.Email, email, StringComparison.OrdinalIgnoreCase))
        {
            user.Email = email;
            user.UserName = email;
            user.NormalizedEmail = _userManager.NormalizeEmail(email);
            user.NormalizedUserName = _userManager.NormalizeName(email);
        }

        var result = await _userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
                ModelState.AddModelError(string.Empty, error.Description);

            return View(model);
        }

        TempData["Success"] = "Profile updated.";
        return RedirectToAction(nameof(Profile));
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();
        return RedirectToAction(nameof(Login));
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult AccessDenied()
    {
        return View();
    }

    private async Task<IActionResult> RedirectToRoleHomeAsync(
        ApplicationUser? user = null)
    {
        user ??= await _userManager.GetUserAsync(User);

        if (user is null)
        {
            return RedirectToAction(nameof(Login));
        }

        var roles = await _userManager.GetRolesAsync(user);

        if (roles.Contains("StoreOwner"))
        {
            return RedirectToAction("StoreOwnerAccess", "Home");
        }

        if (roles.Contains("Customer"))
        {
            return RedirectToAction("CustomerAccess", "Home");
        }

        await _signInManager.SignOutAsync();
        return RedirectToAction(nameof(AccessDenied));
    }

    private void AddIdentityErrors(IdentityResult result)
    {
        foreach (var error in result.Errors)
        {
            ModelState.AddModelError(string.Empty, error.Description);
        }
    }
}