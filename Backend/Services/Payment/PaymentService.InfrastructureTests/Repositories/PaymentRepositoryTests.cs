using Microsoft.EntityFrameworkCore;
using Npgsql.PostgresTypes;
using PaymentService.Domain.Entities;
using PaymentService.Domain.Enums;
using PaymentService.Infrastructure.Persistences;
using PaymentService.Infrastructure.Repositories;
using PaymentService.InfrastructureTests.Fixtures;

namespace PaymentService.InfrastructureTests.Repositories
{
    public class PaymentRepositoryTests : IClassFixture<PostgreSqlFixture>
    {
        private readonly PostgreSqlFixture _fixture;

        public PaymentRepositoryTests(PostgreSqlFixture fixture)
        {
            _fixture = fixture;
        }

        [Fact]
        public async Task AddAsync_WhenPaymentIsValid_ShouldSaveAndRetrivePayment()
        {
            // Arrange
            await _fixture.ResetDatabaseAsync();

            var userId = Guid.NewGuid();
            var orderId = Guid.NewGuid();

            var payment = new Payment(
                orderId,
                userId,
                2000m,
                PaymentMethod.FakePayment);

            // Act
            await using(var writeContext = _fixture.CreateDbContext())
            {
                var repository = new PaymentRepository(writeContext);
                var unitOfWork = new UnitOfWork(writeContext);

                await unitOfWork.ExecuteInTransactionAsync(
                    () => repository.AddAsync(payment));
            }

            // Retrive using a new database
            await using var readContext = _fixture.CreateDbContext();

            var readRepository = new PaymentRepository(readContext);

            var result = await readRepository.GetByIdAsync(payment.Id);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(payment.Id, result.Id);
            Assert.Equal(orderId, result.OrderId);
            Assert.Equal(userId, result.UserId);
            Assert.Equal(2000m, result.Amount);
            Assert.Equal(PaymentMethod.FakePayment, result.Method);
        }

        [Fact]
        public async Task GetByOrderIdAsync_WhenPaymentExists_ShouldReturnPayment()
        {
            // Arrange
            await _fixture.ResetDatabaseAsync();

            var userId = Guid.NewGuid();
            var orderId = Guid.NewGuid();

            var payment = new Payment(
                orderId,
                userId,
                1000m,
                PaymentMethod.FakePayment);

            await using( var writeContext = _fixture.CreateDbContext())
            {
                var writeRepository = new PaymentRepository(writeContext);

                var unitOfWork = new UnitOfWork(writeContext);

                await unitOfWork.ExecuteInTransactionAsync(
                    () => writeRepository.AddAsync(payment));
            }

            //Act
            await using var readContext = _fixture.CreateDbContext();

            var readRepository = new PaymentRepository(readContext);

            var result = await readRepository.GetByOrderIdAsync(orderId);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(orderId, result.OrderId);
            Assert.Equal(payment.Id, result.Id);
            Assert.Equal(userId, result.UserId);
            Assert.Equal(1000m, result.Amount);
            Assert.Equal(PaymentMethod.FakePayment, result.Method);
        }

        [Fact]
        public async Task GetByUserIdAsync_WhenPaymentExist_ShouldRetrunUserPaymentInDesendingOrder()
        {
            // Arrange
            await _fixture.ResetDatabaseAsync();

            var userId = Guid.NewGuid();
            var anotherUserId = Guid.NewGuid();

            var olderPayment = new Payment(
                Guid.NewGuid(),
                userId,
                3000m,
                PaymentMethod.FakePayment);

            var newerPayment = new Payment(
                Guid.NewGuid(),
                userId,
                3000m,
                PaymentMethod.FakePayment);

            var anotherUserPayment = new Payment(
                Guid.NewGuid(),
                anotherUserId,
                3000m,
                PaymentMethod.FakePayment);

            olderPayment.CreatedAt =
                new DateTime(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc);

            newerPayment.CreatedAt =
                new DateTime(2026, 1, 2, 10, 0, 0, DateTimeKind.Utc);

            await using (var writeContext = _fixture.CreateDbContext())
            {
                var writeRepository = new PaymentRepository(writeContext);

                var unitOfWork = new UnitOfWork(writeContext);

                await unitOfWork.ExecuteInTransactionAsync(async
                    () =>
                    {
                        await writeRepository.AddAsync(olderPayment);
                        await writeRepository.AddAsync(newerPayment);
                        await writeRepository.AddAsync(anotherUserPayment);
                    });
            }

            // Act
            await using var readContext = _fixture.CreateDbContext();

            var readRepository = new PaymentRepository(readContext);

            var result = await readRepository.GetByUserIdAsync(userId);

            // Assert
            Assert.Equal(2, result.Count);
            Assert.Equal(newerPayment.Id, result[0].Id);
            Assert.Equal(olderPayment.Id, result[1].Id);

            Assert.All(result, payment =>
                Assert.Equal(userId, payment.UserId));
        }

        [Fact]
        public async Task ExecuteInTransactionAsync_WhenExceptionOcure_ShouldRollbackTransaction()
        {
            // Arrange
            await _fixture.ResetDatabaseAsync();

            var userId = Guid.NewGuid();

            var orderId = Guid.NewGuid();

            var payment = new Payment(
                orderId,
                userId,
                2000m,
                PaymentMethod.FakePayment);

            // Act
            await using ( var writeContext = _fixture.CreateDbContext())
            {
                var writeRepository = new PaymentRepository(writeContext);

                var unitOfWork = new UnitOfWork(writeContext);

                await Assert.ThrowsAsync<InvalidOperationException>(
                    () => unitOfWork.ExecuteInTransactionAsync(async () =>
                    {
                        await writeRepository.AddAsync(payment);

                        throw new InvalidOperationException("Simulated failure");
                    }));
                
                // Verify using new database
                await using var readContext = _fixture.CreateDbContext();
                
                var readRepository = new PaymentRepository(readContext);

                var result = await readRepository.GetByIdAsync(payment.Id);

                // Assert
                Assert.Null(result);
            }
        }

        [Fact]
        public async Task AddAsync_WhenDublicateOrderId_ShouldThrowException()
        {
            await _fixture.ResetDatabaseAsync();

            var user1Id = Guid.NewGuid();

            var user2Id = Guid.NewGuid();

            var orderId = Guid.NewGuid();

            var payment = new Payment(
                orderId,
                user1Id,
                2000m,
                PaymentMethod.FakePayment);

            var payment2 = new Payment(
                orderId,
                user2Id,
                1000m,
                PaymentMethod.FakePayment);

            // Act
            await using (var writeContext = _fixture.CreateDbContext())
            {
                // Arrange
                var writeRepository = new PaymentRepository(writeContext);

                var unitOfWork = new UnitOfWork(writeContext);

                await Assert.ThrowsAsync<DbUpdateException>(
                    () => unitOfWork.ExecuteInTransactionAsync(async () =>
                    {
                        await writeRepository.AddAsync(payment);
                        await writeRepository.AddAsync(payment2);
                    }));

                // Create new database to rerify
                await using var readContext = _fixture.CreateDbContext();

                var readRepository = new PaymentRepository(readContext);

                var result = await readRepository.GetByOrderIdAsync(orderId);

                // Assert
                Assert.Null(result);
            }
        }
    }
}
