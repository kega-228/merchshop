namespace WebApplication1.Models;

abstract class OrderStatus
{
    public const string Cart = "Cart";
    public const string Placed = "Placed";
    public const string Cancelled = "Cancelled";
    public const string Completed = "Completed";
    public const string Pending = "Pending";
}