using System.ComponentModel.DataAnnotations;

namespace SariKonek.Web.ViewModels.Products;

public sealed class ProductFormViewModel
{
    public Guid? ProductId { get; set; }

    [Required]
    [StringLength(150)]
    [Display(Name = "Product name")]
    public string Name { get; set; } = string.Empty;

    [Range(typeof(decimal), "0.01", "99999999.99")]
    [DataType(DataType.Currency)]
    public decimal Price { get; set; }

    [Range(0, int.MaxValue)]
    [Display(Name = "Available quantity")]
    public int StockQuantity { get; set; }
}