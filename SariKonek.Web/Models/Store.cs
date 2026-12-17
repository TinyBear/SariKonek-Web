using System.ComponentModel.DataAnnotations;

namespace SariKonek.Web.Models;

public class Store
{
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required]
    public Guid OwnerId { get; set; }

    [Required]
    [StringLength(150)]
    public string StoreName { get; set; } = string.Empty;

    [Required]
    [StringLength(64)]
    public string QRCodeIdentifier { get; set; } =
        Guid.NewGuid().ToString("N");

    [Required]
    [StringLength(250)]
    public string Address { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public ApplicationUser? Owner { get; set; }

    public ICollection<Product> Products { get; set; } = new List<Product>();

    public ICollection<Order> Orders { get; set; } = new List<Order>();
}