using NotificationService.Domain.Enums;

namespace NotificationService.Application.DTOs;
public class CreateNotificationRequest
{
    public Guid UserId { get; set; }

    public string Recipient { get; set; } = string.Empty;

    public string Subject { get; set; } = string.Empty;

    public string Message { get; set; } = string.Empty;

    public NotificationType Type { get; set; }
}
