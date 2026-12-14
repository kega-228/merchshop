using System.Net;
using System.Net.Http.Json;
using AutoMapper;
using FluentValidation;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using TestProject1.integration;
using WebApplication1.Controllers;
using WebApplication1.Models;
using WebApplication1.Models.DTO;
using WebApplication1.Service;
using Xunit.Abstractions;

namespace TestProject1.Unit.Controllers;

public class OrderTests(MerchShopFactory factory, ITestOutputHelper output) : IClassFixture<MerchShopFactory>
{
    [Fact]
    public async Task CreateOrder_ReturnsCreatedAtAction_WithNewOrderId()
    {
        var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<WebApplication1.Models.ApiDbContext>();
        var client = factory.CreateClient();

        var request = new HttpRequestMessage(HttpMethod.Post, "/api/orders");
        var response = await client.SendAsync(request);
        
        if (response.StatusCode != HttpStatusCode.Created)
            output.WriteLine(await response.Content.ReadAsStringAsync());
        
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(response.Headers.Location);

        var created = await response.Content.ReadFromJsonAsync<OrderDto>();
        Assert.NotNull(created);
        Assert.True(created!.Id > 0);
        Assert.EndsWith($"/api/orders/{created.Id}", response.Headers.Location!.ToString());

        var order = await dbContext.Orders.FindAsync(created.Id);
        Assert.NotNull(order);
    }

    [Fact]
    public async Task GetOrderById_ReturnsOk_WithMappedOrder_WhenOrderExists()
    {
        var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<WebApplication1.Models.ApiDbContext>();
        var client = factory.CreateClient();

        var order = new Order
        {
            CreatedAt = DateTime.Now,
            OrderItems = [],
            PlacedAt = null,
            Status = "Cart"
        };
        dbContext.Orders.Add(order);
        await dbContext.SaveChangesAsync();
        
        var request = new HttpRequestMessage(HttpMethod.Get, $"/api/orders/{order.Id}");
        var response = await client.SendAsync(request);
        
        response.EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task GetOrderById_ReturnsNotFound_WhenOrderDoesNotExist()
    {
        var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<WebApplication1.Models.ApiDbContext>();
        var client = factory.CreateClient();

        var order = new Order
        {
            CreatedAt = DateTime.Now,
            OrderItems = [],
            PlacedAt = null,
            Status = "Cart"
        };
        dbContext.Orders.Add(order);
        await dbContext.SaveChangesAsync();
        
        var request = new HttpRequestMessage(HttpMethod.Get, "/api/orders/0");
        var response = await client.SendAsync(request);
        
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }


    [Fact]
    public async Task AddOrderItem_ReturnsOk_WithMappedOrder_WhenOrderIsCart()
    {
        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApiDbContext>();
        var client = factory.CreateClient();

        var product = new Product
        {
            Name = "T-shirt",
            Price = 100m,
            IsAvailable = true 
        };
        var order = new Order
        {
            CreatedAt = DateTime.Now,
            OrderItems = [],
            PlacedAt = null,
            Status = "Cart"
        };
        dbContext.Products.Add(product);
        dbContext.Orders.Add(order);
        await dbContext.SaveChangesAsync();  

        var request = new OrderItemUpdateDto { ProductId = product.Id, Quantity = 3 };

        var response = await client.PostAsJsonAsync($"/api/orders/{order.Id}/items", request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var dto = await response.Content.ReadFromJsonAsync<OrderDto>();
        Assert.NotNull(dto);
        Assert.Equal(order.Id, dto!.Id);
        Assert.Equal("Cart", dto.Status);

        var item = Assert.Single(dto.OrderItems);
        Assert.Equal(product.Id, item.ProductId);
        Assert.Equal(3, item.Quantity);
        Assert.Equal(100m, item.UnitPrice);

        using var verifyScope = factory.Services.CreateScope();
        var verifyDb = verifyScope.ServiceProvider.GetRequiredService<ApiDbContext>();
        var saved = await verifyDb.OrderItems.SingleAsync(oi => oi.OrderId == order.Id);
        Assert.Equal(product.Id, saved.ProductId);
        Assert.Equal(3, saved.Quantity);
        Assert.Equal(100m, saved.UnitPrice);
    }

    [Fact]
    public async Task AddOrderItem_ReturnsNotFound_WhenOrderDoesNotExist()
    {
        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApiDbContext>();
        var client = factory.CreateClient();

        var product = new Product
        {
            Name = "T-shirt",
            Price = 100m,
            IsAvailable = true 
        };
        var order = new Order
        {
            CreatedAt = DateTime.Now,
            OrderItems = [],
            PlacedAt = null,
            Status = "Cart"
        };
        dbContext.Products.Add(product);
        dbContext.Orders.Add(order);
        await dbContext.SaveChangesAsync();  

        var request = new OrderItemUpdateDto { ProductId = product.Id, Quantity = 3 };

        var response = await client.PostAsJsonAsync($"/api/orders/0/items", request);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Theory]
    [InlineData("Placed")]
    [InlineData("Cancelled")]
    [InlineData("Completed")]
    [InlineData("Pending")]
    public async Task AddOrderItem_ReturnsConflict_WhenOrderIsNotCart(string status)
    {
        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApiDbContext>();
        var client = factory.CreateClient();

        var product = new Product
        {
            Name = "T-shirt",
            Price = 100m,
            IsAvailable = true 
        };
        var order = new Order
        {
            CreatedAt = DateTime.Now,
            OrderItems = [],
            PlacedAt = null,
            Status = status
        };
        dbContext.Products.Add(product);
        dbContext.Orders.Add(order);
        await dbContext.SaveChangesAsync();  

        var request = new OrderItemUpdateDto { ProductId = product.Id, Quantity = 3 };

        var response = await client.PostAsJsonAsync($"/api/orders/{order.Id}/items", request);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Theory]
    [InlineData("RemoveMoreThanInCart", HttpStatusCode.BadRequest)] 
    [InlineData("OrderNotCart", HttpStatusCode.Conflict)]             
    [InlineData("ProductUnavailable", HttpStatusCode.Conflict)]        
    [InlineData("ProductNotFound", HttpStatusCode.NotFound)]         
    [InlineData("RemoveItemNotInCart", HttpStatusCode.NotFound)]    
    public async Task AddOrderItem_MapsServiceExceptionsToHttpStatus(string scenario, HttpStatusCode expectedStatus)
    {
        // Arrange
        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApiDbContext>();
        var client = factory.CreateClient();

        var product = new Product
        {
            Name = "T-shirt",
            Price = 100m,
            IsAvailable = scenario != "ProductUnavailable"
        };
        dbContext.Products.Add(product);
        await dbContext.SaveChangesAsync();

        var order = new Order
        {
            CreatedAt = DateTime.Now,
            Status = scenario == "OrderNotCart" ? "Placed" : "Cart",
            OrderItems = scenario == "RemoveMoreThanInCart"
                ? [new OrderItem { ProductId = product.Id, Quantity = 1, UnitPrice = product.Price }]
                : []
        };
        dbContext.Orders.Add(order);
        await dbContext.SaveChangesAsync();

        var request = scenario switch
        {
            "RemoveMoreThanInCart" => new OrderItemUpdateDto { ProductId = product.Id, Quantity = -5 },
            "RemoveItemNotInCart"  => new OrderItemUpdateDto { ProductId = product.Id, Quantity = -1 },
            "ProductNotFound"      => new OrderItemUpdateDto { ProductId = 999_999, Quantity = 1 },
            _                      => new OrderItemUpdateDto { ProductId = product.Id, Quantity = 3 }
        };

        var response = await client.PostAsJsonAsync($"/api/orders/{order.Id}/items", request);

        Assert.Equal(expectedStatus, response.StatusCode);
    }


    [Fact]
    public async Task DeleteOrderItem_ReturnsOk_WithMappedOrder_WhenItemDeleted()
    {
        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApiDbContext>();
        var client = factory.CreateClient();
        var product = new Product
        {
            Name = "T-shirt",
            Price = 1.99m,
            IsAvailable = true
        };
        dbContext.Products.Add(product);
        await dbContext.SaveChangesAsync();
        var order = new Order
        {
            CreatedAt = DateTime.Now,
            OrderItems = [new OrderItem{ ProductId = product.Id, Quantity = 4, UnitPrice = 1.99m }],
            PlacedAt = null,
            Status = "Cart"
        };
        dbContext.Orders.Add(order);
        await dbContext.SaveChangesAsync();
        
        var request = new HttpRequestMessage(HttpMethod.Delete, $"/api/orders/{order.Id}/items/{product.Id}");
        var response = await client.SendAsync(request);
        var updatedOrder = await response.Content.ReadFromJsonAsync<OrderDto>();
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Empty(updatedOrder.OrderItems);
    }

    [Fact]
    public async Task DeleteOrderItem_ReturnsNotFound_WhenOrderDoesNotExist()
    {
        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApiDbContext>();
        var client = factory.CreateClient();
        var product = new Product
        {
            Name = "T-shirt",
            Price = 1.99m,
            IsAvailable = true
        };
        var order = new Order
        {
            CreatedAt = DateTime.Now,
            OrderItems = [new OrderItem{ ProductId = 1, Quantity = 4, UnitPrice = 1.99m }],
            PlacedAt = null,
            Status = "Cart"
        };
        dbContext.Products.Add(product);
        dbContext.Orders.Add(order);
        await dbContext.SaveChangesAsync();
        
        var request = new HttpRequestMessage(HttpMethod.Delete, "/api/orders/0/items/1");
        var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Theory]
    [InlineData("OrderNotCart", HttpStatusCode.Conflict)]   
    [InlineData("EmptyCart", HttpStatusCode.Conflict)]  
    [InlineData("ProductNotInOrder", HttpStatusCode.NotFound)] 
    [InlineData("OrderNotFound", HttpStatusCode.NotFound)]       
    public async Task DeleteOrderItem_MapsServiceErrorsToHttpStatus(string scenario, HttpStatusCode expectedStatus)
    {
        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApiDbContext>();
        var client = factory.CreateClient();

        var product = new Product { Name = "T-shirt", Price = 1.99m, IsAvailable = true };
        dbContext.Products.Add(product);
        await dbContext.SaveChangesAsync();

        var order = new Order
        {
            CreatedAt = DateTime.Now,
            Status = scenario == "OrderNotCart" ? "Placed" : "Cart",
            OrderItems = scenario == "EmptyCart"
                ? []
                : [new OrderItem { ProductId = product.Id, Quantity = 1, UnitPrice = product.Price }]
        };
        dbContext.Orders.Add(order);
        await dbContext.SaveChangesAsync();

        var orderId = scenario == "OrderNotFound" ? 999_999 : order.Id;
        var productId = scenario == "ProductNotInOrder" ? 999_999 : product.Id;

        var response = await client.DeleteAsync($"/api/orders/{orderId}/items/{productId}");

        Assert.Equal(expectedStatus, response.StatusCode);
    }


    [Fact]
    public async Task ReduceByOne_ReturnsOk_WithMappedOrder_AndRequestsQuantityMinusOne()
    {
        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApiDbContext>();
        var client = factory.CreateClient();
        var product = new Product
        {
            Name = "T-shirt",
            Price = 1.99m,
            IsAvailable = true
        };
        dbContext.Products.Add(product);
        await dbContext.SaveChangesAsync();
        var order = new Order
        {
            CreatedAt = DateTime.Now,
            OrderItems = [new OrderItem{ ProductId = product.Id, Quantity = 4, UnitPrice = 1.99m }],
            PlacedAt = null,
            Status = "Cart"
        };
        dbContext.Orders.Add(order);
        await dbContext.SaveChangesAsync();
        
        var request = new HttpRequestMessage(HttpMethod.Put, $"/api/orders/{order.Id}/items/reduce/{product.Id}");
        var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var updatedOrder = await response.Content.ReadFromJsonAsync<OrderDto>();
        Assert.NotNull(updatedOrder);
        
        var item = Assert.Single(updatedOrder!.OrderItems);
        Assert.Equal(product.Id, item.ProductId);
        Assert.Equal(3, item.Quantity);
        Assert.Equal(1.99m, item.UnitPrice);
    }

    [Fact]
    public async Task ReduceByOne_ReturnsNotFound_WhenOrderDoesNotExist()
    {
        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApiDbContext>();
        var client = factory.CreateClient();
        var product = new Product
        {
            Name = "T-shirt",
            Price = 1.99m,
            IsAvailable = true
        };
        var order = new Order
        {
            CreatedAt = DateTime.Now,
            OrderItems = [new OrderItem{ ProductId = product.Id, Quantity = 4, UnitPrice = 1.99m }],
            PlacedAt = null,
            Status = "Cart"
        };
        dbContext.Products.Add(product);
        dbContext.Orders.Add(order);
        await dbContext.SaveChangesAsync();
        
        var request = new HttpRequestMessage(HttpMethod.Put, $"/api/orders/{order.Id + 1}/items/reduce/{product.Id}");
        var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Theory]
    [InlineData("OrderNotCart", HttpStatusCode.Conflict)]   
    [InlineData("EmptyCart", HttpStatusCode.NotFound)]  
    [InlineData("ProductNotInOrder", HttpStatusCode.NotFound)] 
    [InlineData("OrderNotFound", HttpStatusCode.NotFound)] 
    public async Task ReduceByOne_MapsServiceExceptionsToHttpStatus(string scenario, HttpStatusCode expectedStatus)
    {
        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApiDbContext>();
        var client = factory.CreateClient();

        var product = new Product { Name = "T-shirt", Price = 1.99m, IsAvailable = true };
        dbContext.Products.Add(product);
        await dbContext.SaveChangesAsync();

        var order = new Order
        {
            CreatedAt = DateTime.Now,
            Status = scenario == "OrderNotCart" ? "Placed" : "Cart",
            OrderItems = scenario == "EmptyCart"
                ? []
                : [new OrderItem { ProductId = product.Id, Quantity = 1, UnitPrice = product.Price }]
        };
        dbContext.Orders.Add(order);
        await dbContext.SaveChangesAsync();

        var orderId = scenario == "OrderNotFound" ? 999_999 : order.Id;
        var productId = scenario == "ProductNotInOrder" ? 999_999 : product.Id;

        var response = await client.PutAsync($"/api/orders/{orderId}/items/reduce/{productId}", null);

        Assert.Equal(expectedStatus, response.StatusCode);
    }


    [Fact]
    public async Task AddOne_ReturnsOk_WithRefreshedOrder_AndRequestsQuantityPlusOne()
    {
        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApiDbContext>();
        var client = factory.CreateClient();
        var product = new Product
        {
            Name = "T-shirt",
            Price = 1.99m,
            IsAvailable = true
        };
        dbContext.Products.Add(product);
        await dbContext.SaveChangesAsync();
        var order = new Order
        {
            CreatedAt = DateTime.Now,
            OrderItems = [new OrderItem{ ProductId = product.Id, Quantity = 4, UnitPrice = 1.99m }],
            PlacedAt = null,
            Status = "Cart"
        };
        dbContext.Orders.Add(order);
        await dbContext.SaveChangesAsync();
        
        var request = new HttpRequestMessage(HttpMethod.Put, $"/api/orders/{order.Id}/items/add/{product.Id}");
        var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var updatedOrder = await response.Content.ReadFromJsonAsync<OrderDto>();
        Assert.NotNull(updatedOrder);
        
        var item = Assert.Single(updatedOrder!.OrderItems);
        Assert.Equal(product.Id, item.ProductId);
        Assert.Equal(5, item.Quantity);
        Assert.Equal(1.99m, item.UnitPrice);
    }

    [Fact]
    public async Task AddOne_ReturnsNotFound_WhenOrderDoesNotExist()
    {
        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApiDbContext>();
        var client = factory.CreateClient();
        var product = new Product
        {
            Name = "T-shirt",
            Price = 1.99m,
            IsAvailable = true
        };
        var order = new Order
        {
            CreatedAt = DateTime.Now,
            OrderItems = [new OrderItem{ ProductId = product.Id, Quantity = 4, UnitPrice = 1.99m }],
            PlacedAt = null,
            Status = "Cart"
        };
        dbContext.Products.Add(product);
        dbContext.Orders.Add(order);
        await dbContext.SaveChangesAsync();
        
        var request = new HttpRequestMessage(HttpMethod.Put, $"/api/orders/{order.Id + 1}/items/add/{product.Id}");
        var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Theory]
    [InlineData("OrderNotCart", HttpStatusCode.Conflict)]         // InvalidOperationException
    [InlineData("ProductUnavailable", HttpStatusCode.Conflict)]   // InvalidOperationException
    [InlineData("ProductNotFound", HttpStatusCode.NotFound)]      // KeyNotFoundException
    [InlineData("OrderNotFound", HttpStatusCode.NotFound)]        // сервис возвращает null
    public async Task AddOne_MapsServiceErrorsToHttpStatus(string scenario, HttpStatusCode expectedStatus)
    {
        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApiDbContext>();
        var client = factory.CreateClient();

        var product = new Product
        {
            Name = "T-shirt",
            Price = 1.99m,
            IsAvailable = scenario != "ProductUnavailable"
        };
        dbContext.Products.Add(product);
        await dbContext.SaveChangesAsync();

        var order = new Order
        {
            CreatedAt = DateTime.Now,
            Status = scenario == "OrderNotCart" ? "Placed" : "Cart",
            OrderItems = [new OrderItem { ProductId = product.Id, Quantity = 1, UnitPrice = product.Price }]
        };
        dbContext.Orders.Add(order);
        await dbContext.SaveChangesAsync();

        var orderId = scenario == "OrderNotFound" ? 999_999 : order.Id;
        var productId = scenario == "ProductNotFound" ? 999_999 : product.Id;

        var response = await client.PutAsync($"/api/orders/{orderId}/items/add/{productId}", null);

        Assert.Equal(expectedStatus, response.StatusCode);
    }

    [Fact]
    public async Task Checkout_ReturnsOk_WithMappedOrder_WhenOrderIsPlaced()
    {
        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApiDbContext>();
        var client = factory.CreateClient();

        var product = new Product { Name = "T-shirt", Price = 1.99m, IsAvailable = true };
        dbContext.Products.Add(product);
        await dbContext.SaveChangesAsync();

        var order = new Order
        {
            CreatedAt = DateTime.Now,
            Status = "Cart",
            PlacedAt = null,
            OrderItems = [new OrderItem { ProductId = product.Id, Quantity = 4, UnitPrice = 1.99m }]
        };
        dbContext.Orders.Add(order);
        await dbContext.SaveChangesAsync();

        var response = await client.PostAsync($"/api/orders/{order.Id}/checkout", null);

        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.OK, $"{response.StatusCode}: {body}");

        var dto = System.Text.Json.JsonSerializer.Deserialize<OrderDto>(
            body, new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web));
        Assert.NotNull(dto);
        Assert.Equal(order.Id, dto!.Id);
        Assert.Equal("Placed", dto.Status);
        Assert.Single(dto.OrderItems);

        using var verifyScope = factory.Services.CreateScope();
        var verifyDb = verifyScope.ServiceProvider.GetRequiredService<ApiDbContext>();
        var saved = await verifyDb.Orders.SingleAsync(o => o.Id == order.Id);
        Assert.Equal("Placed", saved.Status);
        Assert.NotNull(saved.PlacedAt);
    }
    [Fact]
    public async Task Checkout_ReturnsNotFound_WhenOrderDoesNotExist()
    {
        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApiDbContext>();
        var client = factory.CreateClient();
        var product = new Product
        {
            Name = "T-shirt",
            Price = 1.99m,
            IsAvailable = true
        };
        dbContext.Products.Add(product);
        await dbContext.SaveChangesAsync();
        var order = new Order
        {
            CreatedAt = DateTime.Now,
            OrderItems = [new OrderItem{ ProductId = product.Id, Quantity = 4, UnitPrice = 1.99m }],
            PlacedAt = null,
            Status = "Cart"
        };
        dbContext.Orders.Add(order);
        await dbContext.SaveChangesAsync();
        
        var request = new HttpRequestMessage(HttpMethod.Post, $"/api/orders/{order.Id + 1}/checkout");
        var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Theory]
    [InlineData("OrderNotCart", HttpStatusCode.Conflict)]     // InvalidOperationException
    [InlineData("EmptyCart", HttpStatusCode.BadRequest)]      // Exception("Cart is empty.")
    [InlineData("OrderNotFound", HttpStatusCode.NotFound)]    // service returns null
    public async Task Checkout_MapsServiceErrorsToHttpStatus(string scenario, HttpStatusCode expectedStatus)
    {
        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApiDbContext>();
        var client = factory.CreateClient();

        var product = new Product { Name = "T-shirt", Price = 1.99m, IsAvailable = true };
        dbContext.Products.Add(product);
        await dbContext.SaveChangesAsync();

        var order = new Order
        {
            CreatedAt = DateTime.Now,
            Status = scenario == "OrderNotCart" ? "Placed" : "Cart",
            OrderItems = scenario == "EmptyCart"
                ? []
                : [new OrderItem { ProductId = product.Id, Quantity = 1, UnitPrice = product.Price }]
        };
        dbContext.Orders.Add(order);
        await dbContext.SaveChangesAsync();

        var orderId = scenario == "OrderNotFound" ? 999_999 : order.Id;

        var response = await client.PostAsync($"/api/orders/{orderId}/checkout", null);

        Assert.Equal(expectedStatus, response.StatusCode);
    } 
}