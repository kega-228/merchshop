using Microsoft.EntityFrameworkCore;
using WebApplication1.Models;

namespace WebApplication1.Service;

public class OrderService(ApiDbContext context, ILogger<OrderService> logger) : IOrderService
{
    public async Task<List<Order>> GetAllAsync(string userId)
    {
        var orders = await context.Orders.Where(o => o.UserId == userId).ToListAsync();
        return orders;
    }
    
    public async Task<Order?> GetByIdAsync(int id, string userId)
    {
        var order = await context.Orders
            .AsNoTracking()
            .Include(o => o.OrderItems).ThenInclude(oi => oi.Product)
            .FirstOrDefaultAsync(o => o.Id == id);

        if (order == null) return null;
        if (order.UserId != userId)
            throw new UnauthorizedAccessException("This order belongs to another user.");
        return order;
    }

    public async Task<Order> AddNewOrderAsync(string userId)
    {
        var order = new Order
        {
            Status = "Cart",
            UserId = userId,
            CreatedAt = DateTime.Now,
            OrderItems = new List<OrderItem>()
        };
        context.Orders.Add(order);
        await context.SaveChangesAsync();
        logger.LogInformation("Order {OrderId} created.", order.Id);
        return order;
    }

    public async Task<Order?> AddOrderItemAsync(int orderId, int productId, int quantity, string userId)
    {
        
        var order = await context.Orders
            .Include(o => o.OrderItems).ThenInclude(orderItem => orderItem.Product)
            .FirstOrDefaultAsync(o => o.Id == orderId);
        if (order == null)
        {
            logger.LogError("Order {OrderId} not found.", orderId);
            return null;
        }
        if (order.UserId != userId)
            throw new UnauthorizedAccessException("This order belongs to another user.");

        if (order.Status != OrderStatus.Cart)
        {
            logger.LogError("Order {OrderId} is not in the cart.", order.Id);
            throw new InvalidOperationException("Items can only be added to a cart.");
        }

        var existing = order.OrderItems.FirstOrDefault(oi => oi.ProductId == productId);
        if (quantity < 0)
        {
            if (existing == null)
            {
                logger.LogError("Item {ItemId} not found.", productId);
                throw new KeyNotFoundException($"Product {productId} is not in the order.");
            }
            if (-quantity > existing.Quantity)
            {
                logger.LogError("The number of items to reduce is to big");
                throw new ArgumentException("Cannot remove more than is in the cart.");
            }

            existing.Quantity += quantity;
            logger.LogInformation("{I} of {ProductName} has been reduced.", -quantity, existing.Product.Name);
            if (existing.Quantity == 0)
                context.OrderItems.Remove(existing);
        }
        else
        {
            var product = await context.Products.FindAsync(productId);
            if (product == null)
            {
                logger.LogError("Product {ProductId} not found.", productId);
                throw new KeyNotFoundException($"Product {productId} not found.");
            }
            if (!product.IsAvailable)
            {
                logger.LogError("Product {ProductId} is not available.", productId);
                throw new InvalidOperationException("Product is not available.");
            }

            if (existing != null)
            {
                existing.Quantity += quantity;
                logger.LogInformation("{Quantity} of {ProductName} has been added.", quantity, existing.Product.Name);
            }
            else
            {
                order.OrderItems.Add(new OrderItem
                {
                    ProductId = productId,
                    Quantity = quantity,
                    UnitPrice = product.Price
                });
                logger.LogInformation("new item has been added.");
            }
            
        }

        await context.SaveChangesAsync();
        return order;
    }

    public async Task<Order?> DeleteProductAsync(int id, int productId, string userId)
    {
        var order = await context.Orders
            .Include(o => o.OrderItems)
            .FirstOrDefaultAsync(o => o.Id == id);
        if (order == null)
        {
            logger.LogError("Order {Id} not found.", id);
            return null;
        }
        if (order.UserId != userId)
            throw new UnauthorizedAccessException("This order belongs to another user.");
        if (order.Status != OrderStatus.Cart)
        {
            logger.LogError("Order {OrderId} is not in the cart.", order.Id);
            throw new InvalidOperationException("Items can only be deleted from a cart.");
        }
        if (order.OrderItems.Count == 0)
        {
            logger.LogError("Order {OrderId} is empty.", order.Id);
            throw new InvalidOperationException("Cart is empty.");
        }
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

    public async Task<Order?> PlaceOrderAsync(int id, string userId)
    {
        var order = await context.Orders.Include(o => o.OrderItems).FirstOrDefaultAsync(o => o.Id == id);
        if (order == null)
        {
            logger.LogError("Order {Id} not found.", id);
            return null;
        }
        if (order.UserId != userId)
            throw new UnauthorizedAccessException("This order belongs to another user.");
        if (order.Status != OrderStatus.Cart)
        {
            logger.LogError("Order {OrderId} is not in the cart.", order.Id);
            throw new InvalidOperationException("Order is not in cart.");
        }
        if (order.OrderItems.Count == 0)
        {
            logger.LogError("Order {OrderId} is empty.", order.Id);
            throw new Exception("Cart is empty.");
        }
        order.Status = "Placed";
        order.PlacedAt = DateTime.Now;
        await context.SaveChangesAsync();
        logger.LogInformation("Order {OrderId} created.", order.Id);
        return order;
    }

    public async Task<List<Order>> GetAllForAdminAsync() =>
        await context.Orders.AsNoTracking()
            .Include(o => o.OrderItems).ThenInclude(oi => oi.Product)
            .ToListAsync();

    public async Task<Order?> GetByIdForAdminAsync(int id) =>
        await context.Orders.AsNoTracking()
            .Include(o => o.OrderItems).ThenInclude(oi => oi.Product)
            .FirstOrDefaultAsync(o => o.Id == id); 
}