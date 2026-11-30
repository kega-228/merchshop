using FluentValidation;

namespace WebApplication1.Models.Validation;

public class OrderValidation : AbstractValidator<Order>
{
    private static readonly string[] AllowedStatuses =
    [
        OrderStatus.Cart,
        OrderStatus.Placed,
        OrderStatus.Cancelled,
        OrderStatus.Completed,
        OrderStatus.Pending
    ];

    public OrderValidation()
    {
        RuleFor(o => o.Status)
            .NotEmpty().WithMessage("Статус заказа обязателен.")
            .Must(status => AllowedStatuses.Contains(status))
            .WithMessage($"Недопустимый статус заказа. Допустимые значения: {string.Join(", ", AllowedStatuses)}.");
    }
}