namespace WebApplication1.Models.DTO;

public class ShopInfoDto
{
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public string ContactEmail { get; set; } = "";
    public string ContactPhone { get; set; } = "";
    public string Address { get; set; } = "";
    public decimal ExchangeRate { get; set; }
}