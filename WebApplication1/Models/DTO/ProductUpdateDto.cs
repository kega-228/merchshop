namespace WebApplication1.Models.DTO;

public class ProductUpdateDto
{
    public string? Name { get; set; }
    public decimal? Price { get; set; }
    public bool? IsAvailable { get; set; }
}