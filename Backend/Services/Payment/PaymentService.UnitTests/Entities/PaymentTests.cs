using PaymentService.Domain.Enums;
using PaymentService.Domain.Entities;

namespace PaymentService.UnitTests.Entities
{
    public class PaymentTests
    {
        [Fact]
        public void Constructor_WhenValidDataProvided_ShouldCreatePendingPayment()
        {
            // Arrange
            var userId = Guid.NewGuid();
            var orderId = Guid.NewGuid();

            var payment = new Payment(
                orderId,
                userId,
                1000m,
                PaymentMethod.FakePayment);

            // Act & Assert
            Assert.NotEqual(Guid.Empty, payment.Id);
            Assert.Equal(orderId, payment.OrderId);
            Assert.Equal(userId, payment.UserId);
            Assert.Equal(1000m, payment.Amount);
            Assert.Equal(PaymentStatus.Pending, payment.Status);
            Assert.Equal(PaymentMethod.FakePayment, payment.Method);
            Assert.NotEqual(default, payment.CreatedAt);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1000)]
        public void Constructor_WhenAmountIsZeroOrNegative_ShouldthrowArgumentException(decimal amount)
        {
            // Arrange
            var userId = Guid.NewGuid();
            var orderId = Guid.NewGuid();

            // Act & Assert
            Assert.Throws<ArgumentException>(
                () => new Payment(
                orderId,
                userId,
                amount,
                PaymentMethod.FakePayment));
        }

        [Fact]
        public void StartProcessing_WhenPaymentIsPending_ShouldChangeStatusToProcessing()
        {
            // Arrange
            var userId = Guid.NewGuid();
            var orderId = Guid.NewGuid();

            var payment = new Payment(
                orderId,
                userId,
                1000m,
                PaymentMethod.FakePayment);
            
            // Act
            payment.StartProcessing();

            // Assert
            Assert.Equal(PaymentStatus.Processing, payment.Status);
            Assert.NotNull(payment.UpdatedAt);
        }

        [Fact]
        public void Complete_WhenStatusIsProcessing_ShouldChangeStatusToCompleted()
        {
            // Arrange
            var orderId = Guid.NewGuid();
            var userId = Guid.NewGuid();
            var transactionId = Guid.NewGuid().ToString();

            var payment = new Payment(
                orderId,
                userId,
                5000m,
                PaymentMethod.FakePayment);

            // Act
            payment.StartProcessing();
            
            payment.Complete(transactionId);

            // Assert
            Assert.Equal(PaymentStatus.Completed, payment.Status);
            Assert.NotNull(payment.UpdatedAt);
            Assert.Equal(transactionId, payment.TransactionId);
        }

        [Fact]
        public void Fail_WhenPaymentIsProcessing_ShouldCanageStatusToFailed()
        {
            // Arrange
            var orderId = Guid.NewGuid();
            var userId = Guid.NewGuid();

            var payment = new Payment(
                orderId,
                userId,
                2000m,
                PaymentMethod.FakePayment);

            // Act
            payment.StartProcessing();

            payment.Fail();

            // Assert
            Assert.Equal(PaymentStatus.Failed, payment.Status);
            Assert.NotNull(payment.UpdatedAt);
        }

        [Fact]
        public void Cancel_WhenPaymentIsPending_ShouldChangeStatusToCancelled()
        {
            // Arrange
            var orderId = Guid.NewGuid();
            var userId = Guid.NewGuid();

            var payment = new Payment(
                orderId,
                userId,
                2000m,
                PaymentMethod.FakePayment);

            // Act
            payment.Cancel();

            // Assert
            Assert.Equal(PaymentStatus.Cancelled, payment.Status);
            Assert.NotNull(payment.UpdatedAt);
        }

        [Fact]
        public void StartProcessing_WhenPaymentIsAlreadyProcessing_ShouldThrowInvalidOperationException()
        {
            // Arrange
            var orderId = Guid.NewGuid();
            var userId = Guid.NewGuid();

            var payment = new Payment(
                orderId,
                userId,
                2000m,
                PaymentMethod.FakePayment);

            // Act
            payment.StartProcessing();

            // Assert
            Assert.Throws<InvalidOperationException>(
               () => payment.StartProcessing());

            Assert.Equal(PaymentStatus.Processing, payment.Status);
            Assert.NotNull(payment.UpdatedAt);
        }

        [Fact]
        public void Complete_WhenPaymentIsFailed_ShouldThrowInvalidOperationException()
        {
            // Arrange
            var orderId = Guid.NewGuid();
            var userId = Guid.NewGuid();

            var payment = new Payment(
                orderId,
                userId,
                2000m,
                PaymentMethod.FakePayment);

            // Act
            payment.StartProcessing();

            payment.Fail();


            // Assert
            Assert.Throws<InvalidOperationException>(
                () => payment.Complete());

            Assert.Equal(PaymentStatus.Failed, payment.Status);
            Assert.NotNull(payment.UpdatedAt);
        }

        [Fact]
        public void Fail_WhenPaymentIsNotProcessing_ShouldThrowInvalidOperationException()
        {
            // Arrange
            var orderId = Guid.NewGuid();
            var userId = Guid.NewGuid();

            var payment = new Payment(
                orderId,
                userId,
                2000m,
                PaymentMethod.FakePayment);

            // Act & Assert
            Assert.Throws<InvalidOperationException>(
                () => payment.Fail());

            Assert.Equal(PaymentStatus.Pending, payment.Status);
            Assert.Null(payment.UpdatedAt);
        }
    }
}
