using System.ComponentModel.DataAnnotations;

namespace SariKonek.Web.ViewModels.Account;

public sealed class RegisterViewModel : IValidatableObject
{
    [Required]
    [StringLength(60, MinimumLength = 1)]
    [Display(Name = "First Name")]
    public string FirstName { get; set; } = string.Empty;

    [Required]
    [StringLength(60, MinimumLength = 1)]
    [Display(Name = "Last Name")]
    public string LastName { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    [StringLength(256)]
    [Display(Name = "Email Address")]
    public string Email { get; set; } = string.Empty;

    [Required]
    [StringLength(100, MinimumLength = 8)]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    [Required]
    [DataType(DataType.Password)]
    [Display(Name = "Confirm Password")]
    [Compare(nameof(Password), ErrorMessage = "The passwords do not match.")]
    public string ConfirmPassword { get; set; } = string.Empty;

    [Required]
    [RegularExpression("^(Customer|StoreOwner)$",
        ErrorMessage = "Select either Customer or Store.")]
    [Display(Name = "Account Type")]
    public string AccountType { get; set; } = "Customer";

    [StringLength(150)]
    [Display(Name = "Store Name")]
    public string? StoreName { get; set; }

    [StringLength(250)]
    [Display(Name = "Store Address")]
    public string? StoreAddress { get; set; }

    public IEnumerable<ValidationResult> Validate(
        ValidationContext validationContext)
    {
        if (AccountType == "StoreOwner")
        {
            if (string.IsNullOrWhiteSpace(StoreName))
            {
                yield return new ValidationResult(
                    "Store Name is required for a Store account.",
                    new[] { nameof(StoreName) });
            }

            if (string.IsNullOrWhiteSpace(StoreAddress))
            {
                yield return new ValidationResult(
                    "Store Address is required for a Store account.",
                    new[] { nameof(StoreAddress) });
            }
        }
    }
}