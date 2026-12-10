using OrderService.Domain.Enums;

namespace OrderService.Application.DTOs;
public class OrderResponse
{
    public Guid Id { get; set; }

    public Guid UserId { get; set; }

    public decimal TotalAmount { get; set; }

    public OrderStatus Status { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public List<OrderItemResponse> Items { get; set; } = new();
}
