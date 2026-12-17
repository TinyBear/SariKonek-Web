using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace SariKonek.Web.Models;

public class ApplicationUser : IdentityUser<Guid>
{
    [Required]
    [StringLength(150)]
    public string FullName { get; set; } = string.Empty;

    public ICollection<Store> OwnedStores { get; set; } = new List<Store>();

    public ICollection<Order> CustomerOrders { get; set; } = new List<Order>();
}