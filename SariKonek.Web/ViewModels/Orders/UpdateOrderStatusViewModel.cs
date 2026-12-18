using System.ComponentModel.DataAnnotations;
using SariKonek.Web.Models;

namespace SariKonek.Web.ViewModels.Orders;

public sealed class UpdateOrderStatusViewModel
{
    public Guid OrderId { get; set; }

    [Required]
    [EnumDataType(typeof(OrderStatus))]
    public OrderStatus Status { get; set; }
}