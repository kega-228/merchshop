using System.Runtime.InteropServices;

namespace WebApplication1.Models.DTO;

public class OrderDto
{
    public int Id { get; set; }
    public string Status { get; set; }
    public List<OrderItemDto> OrderItems { get; set; }
    public decimal Price { get; set; }
}
public class OrderItemDto
{
    public int ProductId { get; set; }
    public string ProductName { get; set; }
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal TotalPrice { get; set; }
}

public class OrderItemUpdateDto
{
    public int Quantity { get; set; }
    public int ProductId { get; set; }
}