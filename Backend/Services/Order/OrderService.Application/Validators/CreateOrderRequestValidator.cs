using OrderService.Application.DTOs;
using FluentValidation;

namespace OrderService.Application.Validators;
public class CreateOrderRequestValidator : AbstractValidator<CreateOrderRequest>
{
    public CreateOrderRequestValidator()
    {
        RuleFor(x => x.CartId)
            .NotEmpty()
            .WithMessage("Cart Id is required.");
    }
}