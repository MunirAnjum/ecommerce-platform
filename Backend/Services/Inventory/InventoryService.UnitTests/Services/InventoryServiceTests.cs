using InventoryService.Application.DTOs;
using InventoryService.Application.Interfaces;
using InventoryService.Application.Services;
using InventoryService.Domain.Entities;
using Moq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace InventoryService.UnitTests.Services
{
    public class InventoryServiceTests
    {
        private readonly Mock<IInventoryRepository> _inventoryRepositoryMock;
        private readonly global:: InventoryService.Application.Services.InventoryService _sut;

        public InventoryServiceTests()
        {
            _inventoryRepositoryMock = new Mock<IInventoryRepository>();

            _sut = new global:: InventoryService.Application.Services.InventoryService(_inventoryRepositoryMock.Object);
        }

        [Fact]
        public async Task CreateAsync_WhenValidRequest_ShouldCreateInventory()
        {
            // Arrange
            var productId = Guid.NewGuid();

            var request = new CreateInventoryRequest
            {
                ProductId = productId,
                InitialQuantity = 100
            };

            _inventoryRepositoryMock
                .Setup(x => x.GetByProductIdAsync(productId))
                .ReturnsAsync((InventoryItem?)null);

            // Act & Assert
            var result = await _sut.CreateAsync(request);

            Assert.Equal(productId, result.ProductId);
            Assert.Equal(100, result.AvailableQuantity);
            Assert.Equal(0, result.ReservedQuantity);

            _inventoryRepositoryMock.Verify(
                x => x.AddAsync(It.IsAny<InventoryItem>()), 
                Times.Once);
        }

        [Fact]
        public async Task CreateAsync_WhenInventoryAlreadyExists_ShouldShowInvalidOperationException()
        {
            // Arrange
            var productId = Guid.NewGuid();

            var request = new CreateInventoryRequest
            {
                ProductId = productId,
                InitialQuantity = 100
            };

            var existingInventory = new InventoryItem(productId, 50);

            _inventoryRepositoryMock
                .Setup(x => x.GetByProductIdAsync(productId))
                .ReturnsAsync(existingInventory);

            // Act & Assert
            await Assert.ThrowsAsync<InvalidOperationException>(
                () => _sut.CreateAsync(request));

            _inventoryRepositoryMock.Verify(
                x => x.AddAsync(It.IsAny<InventoryItem>()),
                Times.Never);
        }

        [Fact]
        public async Task AddStockAsync_WhenAddValidStockRequest_ShouldIncreaseStock()
        {
            // Arrange
            var productId = Guid.NewGuid();

            var inventory = new InventoryItem(productId, 50);

            var request = new UpdateStockQuantity
            {
                Quantity = 100
            };

            _inventoryRepositoryMock
                .Setup(x => x.GetByProductIdAsync(productId))
                .ReturnsAsync(inventory);

            // Act
            var result = await _sut.AddStockAsync(productId, request);

            // Assert

            _inventoryRepositoryMock.Verify(
                x => x.UpdateAsync(inventory),
                Times.Once);
            
            Assert.Equal(productId, result.ProductId);
            Assert.Equal(150, result.AvailableQuantity);
        }

        [Fact]
        public async Task AddStockAsync_WhenInventoryDoesNotExist_ShouldThrowKeyNotFoundException()
        {
            // Arrange
            var productId = Guid.NewGuid();

            var request = new UpdateStockQuantity
            {
                Quantity = 100
            };

            _inventoryRepositoryMock
                .Setup(x => x.GetByProductIdAsync(productId))
                .ReturnsAsync((InventoryItem?)null);

            // Act
            await Assert.ThrowsAsync<KeyNotFoundException>(
                () => _sut.AddStockAsync(productId, request));

            // Assert
            _inventoryRepositoryMock.Verify(
                x => x.UpdateAsync(It.IsAny<InventoryItem>()),
                Times.Never);
        }

        [Fact]
        public async Task ReserveStockAsync_WhenInventoryExists_ShouldReserveStockAndUpdateRepository()
        {
            // Arrange
            var productId = Guid.NewGuid();

            var request = new ReserveStockRequest
            {
                Quantity = 50
            };            

            var inventory = new InventoryItem(productId, 100);

            _inventoryRepositoryMock
                .Setup(x => x.GetByProductIdAsync(productId))
                .ReturnsAsync(inventory);

            // Act
            var result = await _sut.ReserveStockAsync(productId, request);

            // Assert
            _inventoryRepositoryMock.Verify(
                x => x.UpdateAsync(It.IsAny<InventoryItem>()),
                Times.Once);

            Assert.Equal(productId, result.ProductId);
            Assert.Equal(50, result.AvailableQuantity);
            Assert.Equal(50, result.ReservedQuantity);
        }

        [Fact]
        public async Task ReserveStockAsync_WhenInventoryDoesNotExist_ShouldThrowKeyNotFoundException()
        {
            // Arrange
            var productId = Guid.NewGuid();

            var request = new ReserveStockRequest
            {
                Quantity = 50
            };

            _inventoryRepositoryMock
                .Setup(x => x.GetByProductIdAsync(productId))
                .ReturnsAsync((InventoryItem?)null);

            // Act
            await Assert.ThrowsAsync<KeyNotFoundException>(
                () => _sut.ReserveStockAsync(productId, request));

            // Assert
            _inventoryRepositoryMock.Verify(
                x => x.UpdateAsync(It.IsAny<InventoryItem>()),
                Times.Never);

        }

        [Fact]
        public async Task ReleaseStockAsync_WhenInventoryExists_ShouldReleaseReservationAndUpdateRepository()
        {
            // Arrange
            var productId = Guid.NewGuid();

            var inventory = new InventoryItem(productId, 200);

            var request = new ReserveStockRequest
            {
                Quantity = 50
            };

            _inventoryRepositoryMock
                .Setup(x => x.GetByProductIdAsync(productId))
                .ReturnsAsync(inventory);

            // Act
            var reservationResult = await _sut.ReserveStockAsync(productId, request);

            var releaseResult = await _sut.ReleaseStockAsync(productId, request);

            // Assert
            Assert.Equal(150, reservationResult.AvailableQuantity);
            Assert.Equal(50, reservationResult.ReservedQuantity);

            Assert.Equal(200, releaseResult.AvailableQuantity);
            Assert.Equal(0, releaseResult.ReservedQuantity);

            _inventoryRepositoryMock.Verify(
                x => x.UpdateAsync(It.IsAny<InventoryItem>()),
                Times.Exactly(2));
        }

        [Fact]
        public async Task ConfirmReservationAsync_WhenInventoryExists_ShouldConfirmReservationAndUpdateRepository()
        {
            // Arrange
            var productId = Guid.NewGuid();

            var inventory = new InventoryItem(productId, 150);
            
            var request = new ReserveStockRequest
            {
                Quantity = 50
            };

            _inventoryRepositoryMock
                .Setup(x => x.GetByProductIdAsync(productId))
                .ReturnsAsync(inventory);

            // Act
            var reservationResult = await _sut.ReserveStockAsync(productId, request);

            var confirmResult = await _sut.ConfirmReservationAsync(productId, request);

            // Assert
            Assert.Equal(productId, reservationResult.ProductId);
            Assert.Equal(50, reservationResult.ReservedQuantity);
            Assert.Equal(100, reservationResult.AvailableQuantity);

            Assert.Equal(100, confirmResult.AvailableQuantity);
            Assert.Equal(0, confirmResult.ReservedQuantity);

            _inventoryRepositoryMock.Verify(
                x => x.UpdateAsync(It.IsAny<InventoryItem>()),
                Times.Exactly(2));
        }
    }
}
