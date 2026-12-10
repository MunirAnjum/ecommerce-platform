using Moq;
using PaymentService.Application.DTOs;
using PaymentService.Application.Events;
using PaymentService.Application.Interfaces;
using PaymentService.Application.Outbox;
using PaymentService.Domain.Entities;
using PaymentService.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PaymentService.UnitTests.Services
{
    public class PaymentServiceTests
    {
        private readonly Mock<IPaymentRepository> _paymentRepositoryMock = new();
        private readonly Mock<IOrderServiceClient> _orderServiceClientMock = new();
        private readonly Mock<IOutboxRepository> _outboxRepositoryMock = new();
        private readonly Mock<IUnitOfWork> _unitOfWorkMock = new();

        private PaymentService.Application.Services.PaymentService CreateSut()
        {
            return new PaymentService.Application.Services.PaymentService(
                _paymentRepositoryMock.Object,
                _orderServiceClientMock.Object,
                _outboxRepositoryMock.Object,
                _unitOfWorkMock.Object);
        }

        [Fact]
        public async Task CreateAsync_WhenValidOrderProvided_ShouldCreateAndSavePayment()
        {
            // Arrange
            var orderId = Guid.NewGuid();
            var userId = Guid.NewGuid();

            var request = new CreatePaymentRequest
            {
                OrderId = orderId,
                Method = PaymentMethod.FakePayment
            };

            var order = new OrderDetailsResponse
            {
                Id = orderId,
                UserId = userId,
                TotalAmount = 2000m,
                Status = OrderStatus.Pending
            };

            // Act
            _orderServiceClientMock
                .Setup(x => x.GetOrderByIdAsync(orderId))
                .ReturnsAsync(order);

            _paymentRepositoryMock
                .Setup(x => x.GetByOrderIdAsync(orderId))
                .ReturnsAsync((Payment?)null);

            _unitOfWorkMock
                .Setup(x => x.ExecuteInTransactionAsync(It.IsAny<Func<Task>>()))
                .Returns((Func<Task> action) => action());

            var sut = CreateSut();

            var result = await sut.CreateAsync(userId, request);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(PaymentStatus.Pending, result.Status);

            _paymentRepositoryMock.Verify(
                x => x.AddAsync(It.IsAny<Payment>()),
                Times.Once());

                _unitOfWorkMock.Verify(
                x => x.ExecuteInTransactionAsync(It.IsAny<Func<Task>>()),
                Times.Once);

            Assert.Equal(orderId, result.OrderId);
            Assert.Equal(userId, result.UserId);
            Assert.Equal(2000m, result.Amount);
            Assert.Equal(PaymentMethod.FakePayment, result.Method);
            Assert.Equal(PaymentStatus.Pending, result.Status);
        }

        [Fact]
        public async Task CreateAsync_WhenOrderDoesNotExist_ShouldThrowKeyNotFoundException()
        {
            // Arrange
            var userId = Guid.NewGuid();
            var orderId = Guid.NewGuid();

            var request = new CreatePaymentRequest
            {
                OrderId = orderId,
                Method = PaymentMethod.FakePayment
            };

            _orderServiceClientMock
                .Setup(x => x.GetOrderByIdAsync(orderId))
                .ReturnsAsync((OrderDetailsResponse?)null);

            // Sut & Assert
            var sut = CreateSut();

            await Assert.ThrowsAsync<KeyNotFoundException>(
                () => sut.CreateAsync(userId, request));

            _paymentRepositoryMock.Verify(
                x => x.AddAsync(It.IsAny<Payment>()),
                Times.Never);

            _unitOfWorkMock.Verify(
                x => x.ExecuteInTransactionAsync(It.IsAny<Func<Task>>()),
                Times.Never);
        }

        [Fact]
        public async Task CreateAsync_WhenOrderBelongToAnotherUser_ShouldThrowUnauthorizedAccessException()
        {
            // Arrange
            var userId1 = Guid.NewGuid();
            var userId2 = Guid.NewGuid();

            var orderId = Guid.NewGuid();

            var request = new CreatePaymentRequest
            {
                OrderId = orderId,
                Method= PaymentMethod.FakePayment
            };

            var order = new OrderDetailsResponse
            {
                Id = orderId,
                UserId = userId1,
                TotalAmount = 2000m,
                Status = OrderStatus.Pending
            };

            _orderServiceClientMock
                .Setup(x => x.GetOrderByIdAsync(orderId))
                .ReturnsAsync(order);

            // Act & Assert
            var sut = CreateSut();

            await Assert.ThrowsAsync<UnauthorizedAccessException>(
                () => sut.CreateAsync(userId2, request));

            _paymentRepositoryMock.Verify(
                x => x.AddAsync(It.IsAny<Payment>()),
                Times.Never);

            _unitOfWorkMock.Verify(
                x => x.ExecuteInTransactionAsync(It.IsAny<Func<Task>>()),
                Times.Never);
        }

        [Fact]
        public async Task CreateAsync_WhenOrderIsNotPending_ShouldThrowInvalidOperationException()
        {
            // Arrange
            var userId = Guid.NewGuid();
            var orderId = Guid.NewGuid();

            var request = new CreatePaymentRequest
            {
                OrderId = orderId,
                Method = PaymentMethod.FakePayment
            };

            var order = new OrderDetailsResponse
            {
                Id = orderId,
                UserId = userId,
                TotalAmount = 1000m,
                Status = OrderStatus.Processing
            };

            _orderServiceClientMock
                .Setup(x => x.GetOrderByIdAsync(orderId))
                .ReturnsAsync(order);

            // Act & Assert
            var sut = CreateSut();
            await Assert.ThrowsAsync<InvalidOperationException>(
                () => sut.CreateAsync(userId, request));

            _paymentRepositoryMock.Verify(
                x => x.AddAsync(It.IsAny<Payment>()),
                Times.Never);

            _unitOfWorkMock.Verify(
                x => x.ExecuteInTransactionAsync(It.IsAny<Func<Task>>()),
                Times.Never);
        }

        [Fact]
        public async Task CreateAsync_WhenPaymentAlreadyExist_ShouldThrowInvalidOperationException()
        {
            // Arrange
            var userId = Guid.NewGuid();
            var orderId = Guid.NewGuid();

            var order = new OrderDetailsResponse
            {
                Id = orderId,
                UserId = userId,
                TotalAmount = 2000m,
                Status = OrderStatus.Pending
            };

            var existingPayment = new Payment(
                orderId,
                userId,
                amount: 2000m,
                PaymentMethod.FakePayment);

            var request = new CreatePaymentRequest
            {
                OrderId = orderId,
                Method = PaymentMethod.FakePayment
            };

            _orderServiceClientMock
                .Setup(x => x.GetOrderByIdAsync(orderId))
                .ReturnsAsync(order);

            _paymentRepositoryMock
                .Setup(x => x.GetByOrderIdAsync(orderId))
                .ReturnsAsync(existingPayment);

            // Act & Assert
            var sut = CreateSut();

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => sut.CreateAsync(userId, request));

            _paymentRepositoryMock.Verify(
                x => x.AddAsync(It.IsAny<Payment>()),
                Times.Never);

            _unitOfWorkMock.Verify(
                x => x.ExecuteInTransactionAsync(It.IsAny<Func<Task>>()),
                Times.Never);
        }

        [Fact]
        public async Task ProcessAsync_WhenPaymentProcessingSucceeds_ShouldCompletePaymentAndPublishEvent()
        {
            // Arrange
            var userId = Guid.NewGuid();
            var orderId = Guid.NewGuid();

            var payment = new Payment(
                orderId,
                userId,
                amount: 2000m,
                PaymentMethod.FakePayment);

            var paymentId = payment.Id;

            var request = new ProcessPaymentRequest
            {
                ShouldSucceed = true
            };

            _paymentRepositoryMock
                .Setup(x => x.GetByIdAsync(paymentId))
                .ReturnsAsync(payment);

            _unitOfWorkMock
                .Setup(x => x.ExecuteInTransactionAsync(It.IsAny<Func<Task>>()))
                .Returns((Func<Task> Action) => Action());

            _orderServiceClientMock
                .Setup(x => x.ConfirmPaymentAsync(orderId))
                .Returns(Task.CompletedTask);

            // Act
            var sut = CreateSut();

            var result = await sut.ProcessAsync(userId, paymentId, request);

            // Assert
            Assert.Equal(PaymentStatus.Completed, result.Status);
            Assert.Equal(orderId, result.OrderId);
            Assert.NotNull(result.TransactionId);

            _paymentRepositoryMock.Verify(
                x => x.UpdateAsync(It.Is<Payment>(p =>
                p.Id == paymentId &&
                p.Status == PaymentStatus.Completed)),
                Times.Once);

            _outboxRepositoryMock.Verify(
                x => x.AddAsync(It.Is<OutboxMessage>(message =>
                message.EventType == nameof(PaymentCompletedEvent) &&
                message.RoutingKey == "payment.completed")),
                Times.Once);

            _orderServiceClientMock.Verify(
                x => x.ConfirmPaymentAsync(orderId),
                Times.Once);
        }

        [Fact]
        public async Task ProcessAsync_WhenPaymentProcessingFails_ShouldFailPaymentAndPublishEvent()
        {
            //Arrange
            var orderId = Guid.NewGuid();
            var userId = Guid.NewGuid();

            var payment = new Payment(
                orderId,
                userId,
                2000m,
                PaymentMethod.FakePayment);

            var paymentId = payment.Id;

            var request = new ProcessPaymentRequest
            {
                ShouldSucceed = false
            };

            _paymentRepositoryMock
                .Setup(x => x.GetByIdAsync(paymentId))
                .ReturnsAsync(payment);

            _unitOfWorkMock
               .Setup(x => x.ExecuteInTransactionAsync(It.IsAny<Func<Task>>()))
               .Returns((Func<Task> action) => action());

            // Act
            var sut = CreateSut();

            var result = await sut.ProcessAsync(userId, paymentId, request);

            // Assert
            Assert.Equal(PaymentStatus.Failed, result.Status);
            Assert.Equal(orderId, result.OrderId);
            Assert.Null(result.TransactionId);


            _paymentRepositoryMock.Verify(
                x => x.UpdateAsync(It.Is<Payment>(p =>
                p.Id == paymentId &&
                p.Status == PaymentStatus.Failed)),
                Times.Once);

            _outboxRepositoryMock.Verify(
                x => x.AddAsync(It.Is<OutboxMessage>(message =>
                message.EventType == nameof(PaymentFailedEvent) &&
                message.RoutingKey == "payment.failed")),
                Times.Once);

            _orderServiceClientMock.Verify(
                x => x.ConfirmPaymentAsync(orderId),
                Times.Never);
        }

        [Fact]
        public async Task ProcessAsync_IfPaymentIsCashOnDelevery_ShouldThrowInvalidOperationException()
        {
            // Arrange
            var orderId = Guid.NewGuid();
            var userId = Guid.NewGuid();

            var payment = new Payment(
                orderId,
                userId,
                3000m,
                PaymentMethod.CashOnDelivery);

            var request = new ProcessPaymentRequest
            {
                ShouldSucceed = true
            };

            var paymentId = payment.Id;

            _paymentRepositoryMock
                .Setup(x => x.GetByIdAsync(payment.Id))
                .ReturnsAsync(payment);

            // Act & Assert
            var sut = CreateSut();

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => sut.ProcessAsync(userId, paymentId, request));

            _paymentRepositoryMock.Verify(
                x => x.UpdateAsync(It.IsAny<Payment>()),
                Times.Never);

            _outboxRepositoryMock.Verify(
                x => x.AddAsync(It.IsAny<OutboxMessage>()),
                Times.Never);

            _orderServiceClientMock.Verify(
                x => x.ConfirmPaymentAsync(orderId),
                Times.Never);
        }

        [Fact]
        public async Task ConfirmCashOnDeliveryAsync_WhenValidPayment_ShouldAcceptCashOnDelivery()
        {
            // Arrange
            var userId = Guid.NewGuid();
            var orderId = Guid.NewGuid();

            var payment = new Payment(
                orderId,
                userId,
                3000m,
                PaymentMethod.CashOnDelivery);

            var paymentId = payment.Id;

            _paymentRepositoryMock
                .Setup(x => x.GetByIdAsync(payment.Id))
                .ReturnsAsync(payment);

            _orderServiceClientMock
                .Setup(x => x.AcceptCashOnDeliveryAsync(orderId))
                .Returns(Task.CompletedTask);

            // Act
            var sut = CreateSut();

            var result = await sut.ConfirmCashOnDeliveryAsync(userId, paymentId);

            // Assert
            Assert.Equal(PaymentStatus.Pending, result.Status);
            Assert.Equal(paymentId, result.Id);
            Assert.Equal(orderId, result.OrderId);

            _paymentRepositoryMock.Verify(
                x => x.UpdateAsync(It.IsAny<Payment>()),
                Times.Never);

            _outboxRepositoryMock.Verify(
                x => x.AddAsync(It.IsAny<OutboxMessage>()),
                Times.Never);

            _orderServiceClientMock.Verify(
                x => x.AcceptCashOnDeliveryAsync(orderId),
                Times.Once);

            _orderServiceClientMock.Verify(
                x => x.ConfirmPaymentAsync(orderId),
                Times.Never);
        }

        [Fact]
        public async Task ConfirmCashOnDeliveryAsync_WhenPaymentMethodIsFakePayment_ShouldThrowInvalidOperationException()
        {
            // Arrange
            var userId = Guid.NewGuid();
            var orderId = Guid.NewGuid();

            var payment = new Payment(
                orderId,
                userId,
                2000m,
                PaymentMethod.FakePayment);

            var paymentId = payment.Id;

            _paymentRepositoryMock
                .Setup(x => x.GetByIdAsync(paymentId))
                .ReturnsAsync(payment);

            // Act & Assert
            var sut = CreateSut();

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => sut.ConfirmCashOnDeliveryAsync(userId, paymentId));

            _orderServiceClientMock.Verify(
                x => x.AcceptCashOnDeliveryAsync(orderId),
                Times.Never);

            _paymentRepositoryMock.Verify(
                x => x.UpdateAsync(It.IsAny<Payment>()),
                Times.Never);

            _orderServiceClientMock.Verify(
                x => x.ConfirmPaymentAsync(orderId),
                Times.Never);
        }

        [Fact]
        public async Task GetMyPaymentsAsync_WhenValidUser_ShouldShowListOfPayments()
        {
            // Arrange
            var userId = Guid.NewGuid();
            var orderId = Guid.NewGuid();

            var payment = new Payment(
                orderId,
                userId,
                1000m,
                PaymentMethod.FakePayment);

            var payment2 = new Payment(
                Guid.NewGuid(),
                userId,
                3000m,
                PaymentMethod.CashOnDelivery);

            var payment1Id = payment.Id;
            var payment2Id = payment2.Id;

            _paymentRepositoryMock
                .Setup(x => x.GetByUserIdAsync(userId))
                .ReturnsAsync(new List<Payment> { payment, payment2 });

            // Act
            var sut = CreateSut();

            var result = await sut.GetMyPaymentsAsync(userId);

            // Assert
            _paymentRepositoryMock.Verify(
                x => x.GetByUserIdAsync(userId),
                Times.Once);

            Assert.Equal(2, result.Count);
            Assert.Equal(payment.Id, result[0].Id);
            Assert.Equal(payment2.Id, result[1].Id);
            Assert.Equal(payment.UserId, result[0].UserId);
            Assert.Equal(1000m, result[0].Amount);
        }

        [Fact]
        public async Task GetByIdAsync_WhenValidUserAndPayment_ShouldShowThePayment()
        {
            // Arrange
            var userId = Guid.NewGuid();
            var orderId = Guid.NewGuid();

            var payment = new Payment(
                orderId,
                userId,
                2000m,
                PaymentMethod.FakePayment);

            var paymentId = payment.Id;

            _paymentRepositoryMock
                .Setup(x => x.GetByIdAsync(payment.Id))
                .ReturnsAsync(payment);

            // Act
            var sut = CreateSut();

            var result = await sut.GetByIdAsync(userId, payment.Id);

            // Assert
            _paymentRepositoryMock.Verify(
                x => x.GetByIdAsync(payment.Id),
                Times.Once);

            Assert.Equal(orderId, result.OrderId);
            Assert.Equal(userId, result.UserId);
            Assert.Equal(paymentId, result.Id);
            Assert.Equal(2000m, result.Amount);
        }

        [Fact]
        public async Task GetByIdAsync_WhenPaymentBelongsToAnotherUser_ShouldThrowUnauthorizedAccessException()
        {
            // Arranage
            var userId = Guid.NewGuid();
            var user2Id = Guid.NewGuid();
            var orderId = Guid.NewGuid();

            var payment = new Payment(
                orderId,
                userId,
                3000m,
                PaymentMethod.FakePayment);

            var paymentId = payment.Id;

            _paymentRepositoryMock
                .Setup(x => x.GetByIdAsync(payment.Id))
                .ReturnsAsync(payment);

            // Act & Assert
            var sut = CreateSut();

            await Assert.ThrowsAsync<UnauthorizedAccessException>(
                 () => sut.GetByIdAsync(user2Id, payment.Id));

            _paymentRepositoryMock.Verify(
                x => x.GetByIdAsync(paymentId),
                Times.Once);
        }

        [Fact]
        public async Task GetByIdAsync_WhenPaymentDoesNotExist_ShouldThrowKeyNotFoundException()
        {
            // Arrange
            var userId = Guid.NewGuid();

            var paymentId = Guid.NewGuid();

            // Act & Assert
            var sut = CreateSut();

            await Assert.ThrowsAsync<KeyNotFoundException>(
                () => sut.GetByIdAsync(userId, paymentId));

            _paymentRepositoryMock.Verify(
                x => x.GetByIdAsync(paymentId),
                Times.Once);
        }
    }
}
