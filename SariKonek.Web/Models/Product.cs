using System.ComponentModel.DataAnnotations;

namespace SariKonek.Web.Models;

public class Product
{
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required]
    public Guid StoreId { get; set; }

    [Required]
    [StringLength(150)]
    public string Name { get; set; } = string.Empty;

    [Range(typeof(decimal), "0.01", "9999999999")]
    public decimal Price { get; set; }

    [Range(0, int.MaxValue)]
    public int StockQuantity { get; set; }

    public bool IsArchived { get; set; } = false;

    public Store? Store { get; set; }

    public ICollection<OrderItem> OrderItems { get; set; } =
        new List<OrderItem>();
}