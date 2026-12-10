using Microsoft.EntityFrameworkCore;
using WebApplication1.Models;

namespace WebApplication1.Service;

public class ProductService(ApiDbContext context) : IProductService
{
    public async Task<ICollection<Product>> GetAllAsync()
    {
        var products = await context.Products
            .Where(p => p.IsAvailable)
            .AsNoTracking()
            .ToListAsync();
        return products;
    }
    public async Task<Product?> GetByIdAsync(int id)
    {
        var product = await context.Products.FindAsync(id);
        if (product == null) return null;
        return product;
    }

    public async Task<Product> AddNewProductAsync(Product product)
    {
        context.Products.Add(product);
        await context.SaveChangesAsync();
        return product;
    }

    public async Task<bool> DeleteProductAsync(int Id)
    {
        var product = await context.Products.FindAsync(Id);
        if (product == null) return false;
        context.Products.Remove(product);
        await context.SaveChangesAsync();
        return true;
    }

    public async Task<Product?> UpdateProductAsync(string? name, bool? isAvailable, decimal? price, int id)
    {
        var product = await context.Products.FindAsync(id);
        if (product == null) return null;
        if (!string.IsNullOrWhiteSpace(name))
        {
            product.Name = name;
        }
        if (isAvailable.HasValue)
        {
            product.IsAvailable = isAvailable.Value;
        }
        if (price.HasValue)
        {
            product.Price = price.Value;
        }
        await context.SaveChangesAsync();
        return product;
    }
}