using System.ComponentModel.DataAnnotations;

namespace SariKonek.Web.Models;

public class OrderItem
{
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required]
    public Guid OrderId { get; set; }

    [Required]
    public Guid ProductId { get; set; }

    [Range(1, int.MaxValue)]
    public int Quantity { get; set; }

    [Range(typeof(decimal), "0.01", "9999999999")]
    public decimal UnitPrice { get; set; }

    public Order? Order { get; set; }

    public Product? Product { get; set; }
}