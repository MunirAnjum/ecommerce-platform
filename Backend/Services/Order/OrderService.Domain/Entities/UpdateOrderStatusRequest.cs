using OrderService.Domain.Enums;

namespace OrderService.Domain.Entities;
public class UpdateOrderStatusRequest
{
    public OrderStatus Status { get; set; }
}