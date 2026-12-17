using System.ComponentModel.DataAnnotations;

namespace SariKonek.Web.Models;

public enum OrderStatus
{
    Pending,
    Processing,
    ReadyForPickup,
    Completed,
    Cancelled
}

public class Order
{
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required]
    public Guid CustomerId { get; set; }

    [Required]
    public Guid StoreId { get; set; }

    public OrderStatus Status { get; set; } = OrderStatus.Pending;

    [Range(typeof(decimal), "0", "9999999999")]
    public decimal TotalAmount { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ApplicationUser? Customer { get; set; }

    public Store? Store { get; set; }

    public ICollection<OrderItem> Items { get; set; } =
        new List<OrderItem>();
}