using NotificationService.Application.DTOs;
using NotificationService.Application.Events;

namespace NotificationService.Application.Interfaces
{
    public interface INotificationService
    {
        Task<NotificationResponse> CreateAsync(CreateNotificationRequest request);

        Task<NotificationResponse> GetByIdAsync(Guid userId, Guid notificationId);

        Task<List<NotificationResponse>> GetMyNotificationsAsync(Guid userId);

        Task<NotificationResponse> SendAsync(Guid userId, Guid notificationId);

        Task ProcessPaymentCompletedAsync(PaymentCompletedEvent paymentEvent);

        Task ProcessPaymentFailedAsync(PaymentFailedEvent paymentEvent);

        Task ProcessOrderCreatedAsync(OrderCreatedEvent orderEvent);

        Task ProcessOrderShippedAsync(OrderShippedEvent orderEvent);

        Task ProcessOrderDeliveredAsync(OrderDeliveredEvent orderEvent);
    }
}
