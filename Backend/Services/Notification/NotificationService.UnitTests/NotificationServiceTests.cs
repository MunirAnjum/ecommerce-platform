using Moq;
using NotificationService.Application.Events;
using NotificationService.Application.Interfaces;
using NotificationService.Domain.Entities;
using NotificationService.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace NotificationService.UnitTests
{
    public class NotificationServiceTests
    {
        private readonly Mock<INotificationRepository> _notificationRepositoryMock;
        private readonly Mock<IEmailSender> _emailSenderMock;

        public NotificationServiceTests()
        {
            _notificationRepositoryMock = new Mock<INotificationRepository>();
            _emailSenderMock = new Mock<IEmailSender>();
        }

        private NotificationService.Application.Services.NotificationService CreateSut()
        {
            return new NotificationService.Application.Services.NotificationService(
                _notificationRepositoryMock.Object,
                _emailSenderMock.Object);
        }

        [Fact]
        public async Task ProcessOrderCreatedAcync_WhenEmailIdSentSuccessfully_ShouldSaveNotificationAndMarkAsSent()
        {
            // Arrange
            var userId = Guid.NewGuid();
            var orderId = Guid.NewGuid();

            var orderEvent = new OrderCreatedEvent
            {
                OrderId = orderId,
                Recipient = "muniranjum96@gmail.com",
                TotalAmount = 1200m,
                UserId = userId,
            };

            Notification? savedNotification = null;

            _notificationRepositoryMock
                .Setup(x => x.AddAsync(It.IsAny<Notification>()))
                .Callback<Notification>(notification =>
                {
                    savedNotification = notification;
                })
                .Returns(Task.CompletedTask);

            _emailSenderMock
                .Setup(x => x.SendAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>()))
                .Returns(Task.CompletedTask);

            // Sut
            var sut = CreateSut();
            
            await sut.ProcessOrderCreatedAsync(orderEvent);

            // Assert
            _notificationRepositoryMock.Verify(
                x => x.AddAsync(It.IsAny<Notification>()),
                Times.Once);

            _emailSenderMock.Verify(
                x => x.SendAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>()),
                Times.Once);

            _notificationRepositoryMock.Verify(
                x => x.UpdateAsync(It.Is<Notification>(
                    n => n.Id == savedNotification!.Id)),
                Times.Once);

            Assert.NotNull(savedNotification);
            Assert.Equal(orderId, savedNotification.SourceId);
            Assert.Equal(userId, savedNotification.UserId);
            Assert.Equal(NotificationType.OrderCreated, savedNotification.Type);
            Assert.True(savedNotification.IsSent);
        }

        [Fact]
        public async Task ProcessOrderCreatedAsync_WhenFirstEmailAttemptFailsAndSecondSucceeds_ShouldRetryAndMarkNotificationAsSent()
        {
            // Arrange
            var userId = Guid.NewGuid();
            var orderId = Guid.NewGuid();

            var orderEvent = new OrderCreatedEvent
            {
                OrderId = orderId,
                UserId = userId,
                Recipient = "muniranjum96@gmail.com",
                TotalAmount = 2000m
            };

            Notification? savedNotification = null;

            _notificationRepositoryMock
                .Setup(x => x.AddAsync(It.IsAny<Notification>()))
                .Callback<Notification>(notification =>
                {
                    savedNotification = notification;
                });

            _emailSenderMock
                .SetupSequence(x => x.SendAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>()))
                .ThrowsAsync(new Exception("Email sending failed"))
                .Returns(Task.CompletedTask);

            _notificationRepositoryMock
                .Setup(x => x.GetBySourceIdAsync(orderId, NotificationType.OrderCreated))
                .ReturnsAsync(() => savedNotification);

            // Act & Assert
            var sut = CreateSut();

            await Assert.ThrowsAsync<Exception>(
                () => sut.ProcessOrderCreatedAsync(orderEvent));

            await sut.ProcessOrderCreatedAsync(orderEvent);

            // Assert
            Assert.NotNull(savedNotification);
            Assert.True(savedNotification.IsSent);

            _notificationRepositoryMock.Verify(
                x => x.AddAsync(It.IsAny<Notification>()),
                Times.Once);

            _emailSenderMock.Verify(
                x => x.SendAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>()
                    ),
                Times.Exactly(2));

            _notificationRepositoryMock.Verify(
                x => x.UpdateAsync(It.Is<Notification>(
                    n => n.Id == savedNotification!.Id)),
                Times.Once);
        }
    }
}
