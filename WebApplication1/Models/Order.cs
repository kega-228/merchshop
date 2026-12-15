namespace WebApplication1.Models;

public class Order
{
    public int Id { get; set; }
    public string Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? PlacedAt { get; set; }
    public List<OrderItem> OrderItems { get; set; }
    public string? UserId { get; set; }
    public AppUser? User { get; set; }
}