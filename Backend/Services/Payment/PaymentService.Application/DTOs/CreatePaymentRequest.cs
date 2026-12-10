using PaymentService.Domain.Enums;

namespace PaymentService.Application.DTOs
{
    public class CreatePaymentRequest
    {
        public Guid OrderId { get; set; }

        public PaymentMethod Method { get; set; }
    }
}