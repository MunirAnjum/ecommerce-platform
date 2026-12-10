namespace PaymentService.Infrastructure.Messaging
{
    public interface IRabbitMqPublisher
    {
        Task PublishRawAsync(string routingKey, string payload);
    }
}
