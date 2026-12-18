using WebApplication1.Models;

namespace WebApplication1.Service;

public interface IOrderService
{
    public Task<List<Order>> GetAllAsync(string userId);
    public Task<Order?> GetByIdAsync(int id, string userId);
    public Task<Order> AddNewOrderAsync(string userId);
    public Task<Order?> AddOrderItemAsync(int orderId, int productId, int quantity, string userId);
    public Task<Order?> DeleteProductAsync(int id, int productId, string userId);
    public Task<Order?> PlaceOrderAsync(int id, string userId);
    public Task<List<Order>> GetAllForAdminAsync();
    public Task<Order?> GetByIdForAdminAsync(int id);
}