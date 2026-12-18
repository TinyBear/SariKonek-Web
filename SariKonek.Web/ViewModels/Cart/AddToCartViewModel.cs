using System.ComponentModel.DataAnnotations;

namespace SariKonek.Web.ViewModels.Cart;

public sealed class AddToCartViewModel
{
    [Required]
    public Guid ProductId { get; set; }

    [Range(1, 99)]
    public int Quantity { get; set; } = 1;
}