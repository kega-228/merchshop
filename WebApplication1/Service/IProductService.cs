using WebApplication1.Models;

namespace WebApplication1.Service;

public interface IProductService
{
    public Task<ICollection<Product>> GetAllAsync();
    public Task<Product?> GetByIdAsync(int id);
    public Task<Product> AddNewProductAsync(Product product);
    public Task<Product?> UpdateProductAsync(string? name, bool? isAvailable, decimal? price, int id);
    public Task<bool> DeleteProductAsync(int id);
}