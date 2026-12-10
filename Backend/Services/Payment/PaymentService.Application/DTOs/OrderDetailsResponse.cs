using PaymentService.Domain.Enums;

namespace PaymentService.Application.DTOs
{
    public class OrderDetailsResponse
    {
        public Guid Id { get; set; }

        public Guid UserId { get; set; }

        public decimal TotalAmount { get; set; }

        public OrderStatus Status { get; set; }
    }
}
