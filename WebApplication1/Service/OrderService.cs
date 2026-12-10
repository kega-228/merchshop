using Microsoft.EntityFrameworkCore;
using WebApplication1.Models;

namespace WebApplication1.Service;

public class OrderService(ApiDbContext context) : IOrderService
{
    public async Task<List<Order>> GetAllAsync()
    {
        var orders = await context.Orders.ToListAsync();
        return orders;
    }
    
    public async Task<Order?> GetByIdAsync(int id)
    {
        return await context.Orders
            .AsNoTracking()
            .Include(o => o.OrderItems)
            .ThenInclude(oi => oi.Product)
            .FirstOrDefaultAsync(o => o.Id == id);
    }

    public async Task<Order> AddNewOrderAsync()
    {
        var order = new Order
        {
            Status = "Cart",
            CreatedAt = DateTime.Now,
            OrderItems = new List<OrderItem>()
        };
        context.Orders.Add(order);
        await context.SaveChangesAsync();
        return order;
    }

    public async Task<Order?> AddOrderItemAsync(int orderId, int productId, int quantity)
    {
        
        var order = await context.Orders
            .Include(o => o.OrderItems)
            .FirstOrDefaultAsync(o => o.Id == orderId);
        if (order == null) return null;

        if (order.Status != OrderStatus.Cart)
            throw new InvalidOperationException("Items can only be added to a cart.");

        var existing = order.OrderItems.FirstOrDefault(oi => oi.ProductId == productId);
        if (quantity < 0)
        {
            if (existing == null)
                throw new KeyNotFoundException($"Product {productId} is not in the order.");
            if (-quantity > existing.Quantity)
                throw new ArgumentException("Cannot remove more than is in the cart.");

            existing.Quantity += quantity;
            if (existing.Quantity == 0)
                context.OrderItems.Remove(existing);
        }
        else
        {
            var product = await context.Products.FindAsync(productId);
            if (product == null)
                throw new KeyNotFoundException($"Product {productId} not found.");
            if (!product.IsAvailable)
                throw new InvalidOperationException("Product is not available.");

            if (existing != null)
                existing.Quantity += quantity;
            else
                order.OrderItems.Add(new OrderItem
                {
                    ProductId = productId,
                    Quantity = quantity,
                    UnitPrice = product.Price
                });
        }

        await context.SaveChangesAsync();
        return order;
    }

    public async Task<Order?> DeleteProductAsync(int id, int productId)
    {
        var order = await context.Orders
            .Include(o => o.OrderItems)
            .FirstOrDefaultAsync(o => o.Id == id);
        if (order == null) return null;
        if (order.Status != OrderStatus.Cart) throw new InvalidOperationException("Items can only be deleted from a cart.");
        if (order.OrderItems.Count == 0) throw new InvalidOperationException("Cart is empty.");
        var Items = order.OrderItems;
        var item = Items.FirstOrDefault(oi => oi.ProductId == productId);
        if (item != null)
        {
            context.OrderItems.Remove(item);
        }
        else
        {
            throw new KeyNotFoundException($"Product {productId} not found.");
        }
        await context.SaveChangesAsync();
        return order;
    }

    public async Task<Order?> PlaceOrderAsync(int id)
    {
        var order = await context.Orders.Include(o => o.OrderItems).FirstOrDefaultAsync(o => o.Id == id);
        if (order == null) return null;
        if (order.Status != OrderStatus.Cart) throw new InvalidOperationException("Order is not in cart.");
        if (order.OrderItems.Count == 0) throw new Exception("Cart is empty.");
        order.Status = "Placed";
        order.PlacedAt = DateTime.Now;
        await context.SaveChangesAsync();
        return order;
    }

}