using WebApplication1.Models;

namespace WebApplication1.Service;

public interface IOrderService
{
    public Task<List<Order>> GetAllAsync();
    public Task<Order?> GetByIdAsync(int id);
    public Task<Order> AddNewOrderAsync();
    public Task<Order?> AddOrderItemAsync(int orderId, int productId, int quantity);
    public Task<Order?> DeleteProductAsync(int id, int productId);
    public Task<Order?> PlaceOrderAsync(int id);
}