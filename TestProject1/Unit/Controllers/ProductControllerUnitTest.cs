using AutoMapper;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using WebApplication1.Controllers;
using WebApplication1.Models;
using WebApplication1.Models.DTO;
using WebApplication1.Service;

namespace TestProject1.Unit.Controllers;

public class ProductControllerUnitTest
{
    private readonly Mock<IProductService> _serviceMock = new();
    private readonly Mock<IMapper> _mapperMock = new();
    private readonly ProductController _controller;

    public ProductControllerUnitTest()
    {
        _controller = new ProductController(
            productService: _serviceMock.Object,
            mapper: _mapperMock.Object);
    }


    [Fact]
    public async Task GetAll_ReturnsOk_WithMappedProducts()
    {
        ICollection<Product> products = new List<Product>
        {
            new() { Id = 1, Name = "T-shirt", Price = 25.5m, IsAvailable = true },
            new() { Id = 2, Name = "Mug", Price = 10m, IsAvailable = true }
        };
        var dtos = new List<ProductDTO>
        {
            new() { Id = 1, Name = "T-shirt", Price = 25.5m },
            new() { Id = 2, Name = "Mug", Price = 10m }
        };
        _serviceMock.Setup(s => s.GetAllAsync()).ReturnsAsync(products);
        _mapperMock.Setup(m => m.Map<List<ProductDTO>>(products)).Returns(dtos);

        var result = await _controller.GetAll();

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Equal(StatusCodes.Status200OK, ok.StatusCode);
        var returned = Assert.IsType<List<ProductDTO>>(ok.Value);
        Assert.Same(dtos, returned);
        Assert.Equal(2, returned.Count);
        Assert.Equal("T-shirt", returned[0].Name);
        Assert.Equal(10m, returned[1].Price);
    }

    [Fact]
    public async Task GetAll_ReturnsOkWithEmptyList_WhenThereAreNoProducts()
    {
        ICollection<Product> products = new List<Product>();
        _serviceMock.Setup(s => s.GetAllAsync()).ReturnsAsync(products);
        _mapperMock.Setup(m => m.Map<List<ProductDTO>>(products)).Returns(new List<ProductDTO>());

        var result = await _controller.GetAll();

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var returned = Assert.IsType<List<ProductDTO>>(ok.Value);
        Assert.Empty(returned);
    }

    [Fact]
    public async Task GetAll_CallsServiceAndMapperExactlyOnce()
    {
        ICollection<Product> products = new List<Product>
        {
            new() { Id = 1, Name = "Cap", Price = 15m, IsAvailable = true }
        };
        _serviceMock.Setup(s => s.GetAllAsync()).ReturnsAsync(products);
        _mapperMock.Setup(m => m.Map<List<ProductDTO>>(products)).Returns(new List<ProductDTO>());

        await _controller.GetAll();

        _serviceMock.Verify(s => s.GetAllAsync(), Times.Once);
        _mapperMock.Verify(m => m.Map<List<ProductDTO>>(products), Times.Once);
        _serviceMock.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task GetAll_PropagatesException_WhenServiceThrows()
    {
        _serviceMock.Setup(s => s.GetAllAsync()).ThrowsAsync(new InvalidOperationException("db down"));

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => _controller.GetAll());

        Assert.Equal("db down", ex.Message);
        _mapperMock.Verify(m => m.Map<List<ProductDTO>>(It.IsAny<object>()), Times.Never);
    }


    [Fact]
    public async Task GetById_ReturnsNotFound_WhenProductDoesNotExist()
    {
        _serviceMock.Setup(s => s.GetByIdAsync(It.IsAny<int>())).ReturnsAsync((Product?)null);

        var result = await _controller.GetById(1);

        Assert.IsType<NotFoundResult>(result.Result);
        _mapperMock.Verify(m => m.Map<ProductDTO>(It.IsAny<object>()), Times.Never);
    }
}