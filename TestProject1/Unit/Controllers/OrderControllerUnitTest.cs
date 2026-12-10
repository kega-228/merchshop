using AutoMapper;
using FluentValidation;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using WebApplication1.Controllers;
using WebApplication1.Models;
using WebApplication1.Models.DTO;
using WebApplication1.Service;

namespace TestProject1.Unit.Controllers;

public class OrderControllerUnitTest
{
    private const string ErrorMessage = "boom";

    private readonly Mock<IOrderService> _serviceMock = new();
    private readonly Mock<IMapper> _mapperMock = new();
    private readonly Mock<IValidator<OrderItemUpdateDto>> _validatorMock = new();
    private readonly OrderController _controller;

    public OrderControllerUnitTest()
    {
        _controller = new OrderController(
            mapper: _mapperMock.Object,
            service: _serviceMock.Object,
            itemValidator: _validatorMock.Object);
    }


    private static Order MakeOrder(int id = 1, string status = "Cart") => new()
    {
        Id = id,
        Status = status,
        CreatedAt = DateTime.Now,
        OrderItems = new List<OrderItem>()
    };

    private static OrderDto MakeDto(int id = 1, string status = "Cart") => new()
    {
        Id = id,
        Status = status,
        OrderItems = new List<OrderItemDto>(),
        Price = 0m
    };

    private OrderDto SetupMap(Order order, OrderDto? dto = null)
    {
        dto ??= MakeDto(order.Id, order.Status);
        _mapperMock.Setup(m => m.Map<OrderDto>(order)).Returns(dto);
        return dto;
    }

    private static Exception MakeException(Type type) =>
        (Exception)Activator.CreateInstance(type, ErrorMessage)!;

    private static void AssertErrorResult(ActionResult<OrderDto> result, int expectedStatus)
    {
        var objectResult = Assert.IsAssignableFrom<ObjectResult>(result.Result);
        Assert.Equal(expectedStatus, objectResult.StatusCode);
        Assert.Equal(ErrorMessage, objectResult.Value);
    }

    [Fact]
    public async Task CreateOrder_ReturnsCreatedAtAction_WithNewOrderId()
    {
        _serviceMock.Setup(s => s.AddNewOrderAsync()).ReturnsAsync(MakeOrder(42));

        var result = await _controller.CreateOrder();

        var created = Assert.IsType<CreatedAtActionResult>(result.Result);
        Assert.Equal(StatusCodes.Status201Created, created.StatusCode);
        Assert.Equal(nameof(OrderController.GetOrderById), created.ActionName);
        Assert.Equal(42, created.RouteValues!["id"]);

        var idProperty = created.Value!.GetType().GetProperty("id");
        Assert.NotNull(idProperty);
        Assert.Equal(42, idProperty!.GetValue(created.Value));
    }

    [Fact]
    public async Task CreateOrder_CallsServiceOnce_AndDoesNotUseMapper()
    {
        _serviceMock.Setup(s => s.AddNewOrderAsync()).ReturnsAsync(MakeOrder(1));

        await _controller.CreateOrder();

        _serviceMock.Verify(s => s.AddNewOrderAsync(), Times.Once);
        _mapperMock.Verify(m => m.Map<OrderDto>(It.IsAny<object>()), Times.Never);
    }


    [Fact]
    public async Task GetOrderById_ReturnsOk_WithMappedOrder_WhenOrderExists()
    {
        var order = MakeOrder(5);
        var dto = SetupMap(order);
        _serviceMock.Setup(s => s.GetByIdAsync(5)).ReturnsAsync(order);

        var result = await _controller.GetOrderById(5);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Equal(StatusCodes.Status200OK, ok.StatusCode);
        Assert.Same(dto, ok.Value);
    }

    [Fact]
    public async Task GetOrderById_ReturnsNotFound_WhenOrderDoesNotExist()
    {
        _serviceMock.Setup(s => s.GetByIdAsync(It.IsAny<int>())).ReturnsAsync((Order?)null);

        var result = await _controller.GetOrderById(999);

        Assert.IsType<NotFoundResult>(result.Result);
        _mapperMock.Verify(m => m.Map<OrderDto>(It.IsAny<object>()), Times.Never);
    }


    [Fact]
    public async Task AddOrderItem_ReturnsOk_WithMappedOrder_WhenOrderIsCart()
    {
        var order = MakeOrder(1, "Cart");
        var dto = SetupMap(order);
        _serviceMock.Setup(s => s.AddOrderItemAsync(1, 7, 3)).ReturnsAsync(order);

        var result = await _controller.AddOrderItem(1, new OrderItemUpdateDto { ProductId = 7, Quantity = 3 });

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Same(dto, ok.Value);
        _serviceMock.Verify(s => s.AddOrderItemAsync(1, 7, 3), Times.Once);
    }

    [Fact]
    public async Task AddOrderItem_ReturnsNotFound_WhenOrderDoesNotExist()
    {
        _serviceMock.Setup(s => s.AddOrderItemAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int>()))
            .ReturnsAsync((Order?)null);

        var result = await _controller.AddOrderItem(1, new OrderItemUpdateDto { ProductId = 7, Quantity = 1 });

        Assert.IsType<NotFoundResult>(result.Result);
        _mapperMock.Verify(m => m.Map<OrderDto>(It.IsAny<object>()), Times.Never);
    }

    [Theory]
    [InlineData("Placed")]
    [InlineData("Cancelled")]
    [InlineData("Completed")]
    [InlineData("Pending")]
    public async Task AddOrderItem_ReturnsConflict_WhenOrderIsNotCart(string status)
    {
        var order = MakeOrder(1, status);
        _serviceMock.Setup(s => s.AddOrderItemAsync(1, 7, 1)).ReturnsAsync(order);

        var result = await _controller.AddOrderItem(1, new OrderItemUpdateDto { ProductId = 7, Quantity = 1 });

        Assert.IsType<ConflictResult>(result.Result);
        _mapperMock.Verify(m => m.Map<OrderDto>(It.IsAny<object>()), Times.Never);
    }

    [Theory]
    [InlineData(typeof(ArgumentException), StatusCodes.Status400BadRequest)]
    [InlineData(typeof(InvalidOperationException), StatusCodes.Status409Conflict)]
    [InlineData(typeof(KeyNotFoundException), StatusCodes.Status404NotFound)]
    public async Task AddOrderItem_MapsServiceExceptionsToHttpStatus(Type exceptionType, int expectedStatus)
    {
        _serviceMock.Setup(s => s.AddOrderItemAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int>()))
            .ThrowsAsync(MakeException(exceptionType));

        var result = await _controller.AddOrderItem(1, new OrderItemUpdateDto { ProductId = 7, Quantity = 1 });

        AssertErrorResult(result, expectedStatus);
    }


    [Fact]
    public async Task DeleteOrderItem_ReturnsOk_WithMappedOrder_WhenItemDeleted()
    {
        var order = MakeOrder(2);
        var dto = SetupMap(order);
        _serviceMock.Setup(s => s.DeleteProductAsync(2, 9)).ReturnsAsync(order);

        var result = await _controller.DeleteOrderItem(2, 9);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Same(dto, ok.Value);
        _serviceMock.Verify(s => s.DeleteProductAsync(2, 9), Times.Once);
    }

    [Fact]
    public async Task DeleteOrderItem_ReturnsNotFound_WhenOrderDoesNotExist()
    {
        _serviceMock.Setup(s => s.DeleteProductAsync(It.IsAny<int>(), It.IsAny<int>()))
            .ReturnsAsync((Order?)null);

        var result = await _controller.DeleteOrderItem(2, 9);

        Assert.IsType<NotFoundResult>(result.Result);
        _mapperMock.Verify(m => m.Map<OrderDto>(It.IsAny<object>()), Times.Never);
    }

    [Theory]
    [InlineData(typeof(InvalidOperationException), StatusCodes.Status409Conflict)]
    [InlineData(typeof(KeyNotFoundException), StatusCodes.Status404NotFound)]
    [InlineData(typeof(Exception), StatusCodes.Status400BadRequest)]
    [InlineData(typeof(ArgumentException), StatusCodes.Status400BadRequest)]
    public async Task DeleteOrderItem_MapsServiceExceptionsToHttpStatus(Type exceptionType, int expectedStatus)
    {
        _serviceMock.Setup(s => s.DeleteProductAsync(It.IsAny<int>(), It.IsAny<int>()))
            .ThrowsAsync(MakeException(exceptionType));

        var result = await _controller.DeleteOrderItem(2, 9);

        AssertErrorResult(result, expectedStatus);
    }


    [Fact]
    public async Task ReduceByOne_ReturnsOk_WithMappedOrder_AndRequestsQuantityMinusOne()
    {
        var order = MakeOrder(3);
        var dto = SetupMap(order);
        _serviceMock.Setup(s => s.AddOrderItemAsync(3, 11, -1)).ReturnsAsync(order);

        var result = await _controller.ReduceByOne(3, 11);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Same(dto, ok.Value);
        _serviceMock.Verify(s => s.AddOrderItemAsync(3, 11, -1), Times.Once);
    }

    [Fact]
    public async Task ReduceByOne_ReturnsNotFound_WhenOrderDoesNotExist()
    {
        _serviceMock.Setup(s => s.AddOrderItemAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int>()))
            .ReturnsAsync((Order?)null);

        var result = await _controller.ReduceByOne(3, 11);

        Assert.IsType<NotFoundResult>(result.Result);
        _mapperMock.Verify(m => m.Map<OrderDto>(It.IsAny<object>()), Times.Never);
    }

    [Theory]
    [InlineData(typeof(ArgumentException), StatusCodes.Status400BadRequest)]      // "Cannot remove more than is in the cart."
    [InlineData(typeof(InvalidOperationException), StatusCodes.Status409Conflict)]
    [InlineData(typeof(KeyNotFoundException), StatusCodes.Status404NotFound)]     // товару немає в кошику
    public async Task ReduceByOne_MapsServiceExceptionsToHttpStatus(Type exceptionType, int expectedStatus)
    {
        _serviceMock.Setup(s => s.AddOrderItemAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int>()))
            .ThrowsAsync(MakeException(exceptionType));

        var result = await _controller.ReduceByOne(3, 11);

        AssertErrorResult(result, expectedStatus);
    }


    [Fact]
    public async Task AddOne_ReturnsOk_WithRefreshedOrder_AndRequestsQuantityPlusOne()
    {
        var orderAfterAdd = MakeOrder(4);
        var refreshedOrder = MakeOrder(4);   // AddOne повторно читає замовлення через GetByIdAsync
        SetupMap(orderAfterAdd);
        var refreshedDto = SetupMap(refreshedOrder);
        _serviceMock.Setup(s => s.AddOrderItemAsync(4, 12, 1)).ReturnsAsync(orderAfterAdd);
        _serviceMock.Setup(s => s.GetByIdAsync(4)).ReturnsAsync(refreshedOrder);

        var result = await _controller.AddOne(4, 12);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Same(refreshedDto, ok.Value);
        _serviceMock.Verify(s => s.AddOrderItemAsync(4, 12, 1), Times.Once);
        _serviceMock.Verify(s => s.GetByIdAsync(4), Times.Once);
    }

    [Fact]
    public async Task AddOne_ReturnsNotFound_WhenOrderDoesNotExist()
    {
        _serviceMock.Setup(s => s.AddOrderItemAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int>()))
            .ReturnsAsync((Order?)null);

        var result = await _controller.AddOne(4, 12);

        Assert.IsType<NotFoundResult>(result.Result);
        _serviceMock.Verify(s => s.GetByIdAsync(It.IsAny<int>()), Times.Never);
        _mapperMock.Verify(m => m.Map<OrderDto>(It.IsAny<object>()), Times.Never);
    }

    [Theory]
    [InlineData(typeof(ArgumentException), StatusCodes.Status400BadRequest)]
    [InlineData(typeof(InvalidOperationException), StatusCodes.Status409Conflict)]    // не в кошику / товар недоступний
    [InlineData(typeof(KeyNotFoundException), StatusCodes.Status404NotFound)]         // товару не існує
    public async Task AddOne_MapsServiceExceptionsToHttpStatus(Type exceptionType, int expectedStatus)
    {
        _serviceMock.Setup(s => s.AddOrderItemAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int>()))
            .ThrowsAsync(MakeException(exceptionType));

        var result = await _controller.AddOne(4, 12);

        AssertErrorResult(result, expectedStatus);
    }

    [Fact]
    public async Task Checkout_ReturnsOk_WithMappedOrder_WhenOrderIsPlaced()
    {
        var order = MakeOrder(6, "Placed");
        var dto = SetupMap(order);
        _serviceMock.Setup(s => s.PlaceOrderAsync(6)).ReturnsAsync(order);

        var result = await _controller.Checkout(6);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var returned = Assert.IsType<OrderDto>(ok.Value);
        Assert.Same(dto, returned);
        Assert.Equal("Placed", returned.Status);
        _serviceMock.Verify(s => s.PlaceOrderAsync(6), Times.Once);
    }

    [Fact]
    public async Task Checkout_ReturnsNotFound_WhenOrderDoesNotExist()
    {
        _serviceMock.Setup(s => s.PlaceOrderAsync(It.IsAny<int>())).ReturnsAsync((Order?)null);

        var result = await _controller.Checkout(999);

        Assert.IsType<NotFoundResult>(result.Result);
    }

    [Theory]
    [InlineData(typeof(InvalidOperationException), StatusCodes.Status409Conflict)] 
    [InlineData(typeof(KeyNotFoundException), StatusCodes.Status404NotFound)]
    [InlineData(typeof(Exception), StatusCodes.Status400BadRequest)]  
    public async Task Checkout_MapsServiceExceptionsToHttpStatus(Type exceptionType, int expectedStatus)
    {
        _serviceMock.Setup(s => s.PlaceOrderAsync(It.IsAny<int>()))
            .ThrowsAsync(MakeException(exceptionType));

        var result = await _controller.Checkout(6);

        AssertErrorResult(result, expectedStatus);
    }
}