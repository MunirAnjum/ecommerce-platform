using NotificationService.Domain.Entities;
using NotificationService.Domain.Enums;

namespace NotificationService.Application.Interfaces
{
    public interface INotificationRepository
    {
        Task AddAsync(Notification notification);

        Task<Notification?> GetByIdAsync(Guid id);

        Task<List<Notification>> GetByUserIdAsync(Guid userId);

        Task UpdateAsync(Notification notification);

        Task<Notification?> GetBySourceIdAsync(Guid sourceId, NotificationType type);
    }
}
