namespace PaymentService.Infrastructure.Messaging
{
    public class RabbitMqConstants
    {
        public const string EventExchange = "ecommerce.events";

        public const string PaymentCompletedRoutingKey = "payment.completed";

        public const string PaymentFailedRoutingKey = "payment.failed";
    }
}
