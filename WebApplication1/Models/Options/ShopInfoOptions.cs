using System.ComponentModel.DataAnnotations;

namespace WebApplication1.Models.Options;

public class ShopInfoOptions
{
    [Required(ErrorMessage = "Name is required")]
    [MinLength(3, ErrorMessage = "Name must be at least 3 characters long")]
    public string Name { get; set; } = "";
    [Required(ErrorMessage = "Description is required")]
    [StringLength(500, ErrorMessage = "Description cannot exceed 500 characters")]
    [MinLength(3, ErrorMessage = "Description must be at least 3 characters long")]
    public string Description { get; set; } = "";
    [Required(ErrorMessage = "Email is required")]
    [EmailAddress]
    public string ContactEmail { get; set; } = "";
    [Required(ErrorMessage = "Prone is required")]
    [Phone(ErrorMessage = "Phone number is required")]
    public string ContactPhone { get; set; } = "";
    [Required(ErrorMessage = "Address is required")]
    public string Address { get; set; } = "";
    [Required(ErrorMessage = "Exchange rate is required")]
    [Range(40.00, double.MaxValue, ErrorMessage = "Exchange rate must be between 40.0 and 499.99")]
    public decimal ExchangeRate { get; set; }
}