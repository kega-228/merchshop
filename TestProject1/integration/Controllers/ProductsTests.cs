using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;

namespace TestProject1.integration.Controllers;

public class ProductsTests(MerchShopFactory factory) : IClassFixture<MerchShopFactory>
{
     [Fact]
    public async Task GetProducts_ReturnsOk()
    {
        // GET {{host}}/api/products
        var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<WebApplication1.Models.ApiDbContext>();

        var products = new List<WebApplication1.Models.Product>
        {
            new WebApplication1.Models.Product { Name = "Product 1", Price = 10.0m, IsAvailable = true },
            new WebApplication1.Models.Product { Name = "Product 2", Price = 20.0m, IsAvailable = true },
            new WebApplication1.Models.Product { Name = "Product 3", Price = 30.0m, IsAvailable = false } // Неактивний товар
        };
        dbContext.Products.AddRange(products);
        await dbContext.SaveChangesAsync();

        // Arrange
        var client = factory.CreateClient();


        // Act

        // Повний варіант з HttpRequestMessage, щоб можна було додати заголовки
        var request = new HttpRequestMessage(HttpMethod.Get, "/api/products");
        request.Headers.Accept.Add(new System.Net.Http.Headers.MediaTypeWithQualityHeaderValue("application/json"));
        request.Headers.Add("User-Agent", "IntegrationTestClient");
        request.Headers.Add("Authorization", "Bearer YOUR_TOKEN_HERE");

        

        var response = await client.SendAsync(request);
        // Короткий варіант:
        //var response = await client.GetAsync("/api/products");
        
        // Assert
        response.EnsureSuccessStatusCode(); // Статус код 200-299
        var list = await response.Content.ReadFromJsonAsync<List<WebApplication1.Models.DTO.ProductDTO>>();

        Assert.True(list.Count > 0); // Fail, якщо список порожній




        //Assert.NotNull(content);
    }


    [Fact]
    public async Task GetProduct_ReturnsOk()
    {
        // GET {{host}}/api/products/{id}
        var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<WebApplication1.Models.ApiDbContext>();
        var product = new WebApplication1.Models.Product { Name = "Product 1", Price = 10.0m, IsAvailable = true };

        dbContext.Products.Add(product);
        await dbContext.SaveChangesAsync();
        // Arrange
        var client = factory.CreateClient();
        // Act
        var response = await client.GetAsync($"/api/products/{product.Id}");
        // Assert
        response.EnsureSuccessStatusCode(); // Статус код 200-299
        var productDto = await response.Content.ReadFromJsonAsync<WebApplication1.Models.DTO.ProductDTO>();
        Assert.NotNull(productDto);
        Assert.Equal(product.Id, productDto.Id);
        Assert.Equal(product.Name, productDto.Name);
        Assert.Equal(product.Price, productDto.Price);
    }

}