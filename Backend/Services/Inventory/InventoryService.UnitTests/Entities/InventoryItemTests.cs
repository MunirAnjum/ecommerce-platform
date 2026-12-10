using InventoryService.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using InventoryService.Domain.Exceptions;

namespace InventoryService.UnitTests.Entities
{
    public class InventoryItemTests
    {
        [Fact]
        public void Constructor_WhenValidDataProvide_ShouldInitializeInventory()
        {
            // Arrange
            var productId = Guid.NewGuid();
            var initialQuantity = 100;

            // Act
            var inventory = new InventoryItem(productId, initialQuantity);

            // Assert
            Assert.NotEqual(Guid.Empty, inventory.Id);
            Assert.Equal(productId, inventory.ProductId);
            Assert.Equal(initialQuantity, inventory.AvailableQuantity);
            Assert.Equal(0, inventory.ReservedQuantity);
            Assert.NotEqual(default, inventory.CreatedAt);
        }

        [Fact]
        public void Constructor_WhenInitialQuantityIsNegative_ShouldThrowArgumentException()
        {
            // Arrange
            var productId = Guid.NewGuid();
            var initialQuantity = -10;

            // Act & Assert
            Assert.Throws<ArgumentException>(
                () => new InventoryItem(productId, initialQuantity));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-10)]
        public void AddStock_WhenQuantityIsZeroOrNegative_ShouldThrowInvalidOperation(int quantity)
        {
            // Arrange
            var inventory = new InventoryItem(Guid.NewGuid(), 100);

            // Act
            Assert.Throws<ArgumentException>(
                () => inventory.AddStock(quantity));

            // Assert
            Assert.Equal(100, inventory.AvailableQuantity);
        }

        [Fact]
            public void AddStock_WhenQuantityIdValid_ShouldIncreaseAvailableQuantity()
        {
            // Arrange
            var inventory = new InventoryItem(Guid.NewGuid(), 100);

            // Act
            inventory.AddStock(50);

            // Assert
            Assert.Equal(150, inventory.AvailableQuantity);
        }

        [Fact]
        public void RemoveStock_WhenSufficientStockAvailable_ShouldDecreaseAvailableQuantity()
        {
            // Arrange
            var inventory = new InventoryItem(Guid.NewGuid(), 200);

            // Act
            inventory.RemoveStock(50);

            // Assert
            Assert.Equal(150, inventory.AvailableQuantity);
        }

        [Fact]
        public void RemoveStock_WhenInsufficientStockAvailable_ShouldThrowInvalidOperationException()
        {
            var inventory = new InventoryItem(Guid.NewGuid(), 10);

            Assert.Throws<InvalidOperationException>(
                () => inventory.RemoveStock(40));

            Assert.Equal(10, inventory.AvailableQuantity);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-10)]
        public void RemoveStock_WhenQuantityIsZeroOrNegative_ShouldThrowArgumentException(int quantity)
        {
            var inventory = new InventoryItem(Guid.NewGuid(), 20);

            Assert.Throws<ArgumentException>( 
                () => inventory.RemoveStock(quantity));

            Assert.Equal(20, inventory.AvailableQuantity);
        }

        [Fact]
        public void ReserveStock_WhenSufficientQuantityIsAvailable_ShouldIncreaseReservationStock()
        {
            var productId = Guid.NewGuid();
            var inventory = new InventoryItem(productId, 200);

            inventory.ReserveStock(20);

            Assert.Equal(productId, inventory.ProductId);
            Assert.Equal(180, inventory.AvailableQuantity);
            Assert.Equal(20, inventory.ReservedQuantity);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-12)]
        public void ReserveStock_WhenQuantityIsZeroOrNegative_ShouldThrowArgumentException(int quantity)
        {
            var inventory = new InventoryItem(Guid.NewGuid(), 100);

            Assert.Throws<ArgumentException>(
                () => inventory.ReserveStock(quantity));

            Assert.Equal(100, inventory.AvailableQuantity);
            Assert.Equal(0, inventory.ReservedQuantity);
        }

        [Theory]
        [InlineData(30)]
        [InlineData(50)]
        [InlineData(100)]
        public void ReserveStock_WhenInSufficientStockAvailable_ShouldThrowInsufficienetException(int quantity)
        {
            // Arrange
            var inventory = new InventoryItem(Guid.NewGuid(), 10);

            // Act & Assert
            Assert.Throws<InsufficientStockException>(
                () => inventory.ReserveStock(quantity));

            Assert.Equal(10, inventory.AvailableQuantity);
            Assert.Equal(0, inventory.ReservedQuantity);
        }

        [Fact]
        public void ReleaseReservation_WhenSufficientReserveStockExists_ShouldDecreaseReserveAndIncreaseAvailableQuantity()
        {
            // Arrange
            var inventory = new InventoryItem(Guid.NewGuid(), 150);

            // Act & Assert
            inventory.ReserveStock(50);

            inventory.ReleaseReservation(20);

            Assert.Equal(120, inventory.AvailableQuantity);
            Assert.Equal(30, inventory.ReservedQuantity);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-40)]
        public void ReleaseReservation_WhenQuantityIsZeroOrNegarive_ShoulThrowArgumentException(int quantity)
        {
            // Arrange
            var inventory = new InventoryItem(Guid.NewGuid(), 200);

            // Act & Assert
            Assert.Throws<ArgumentException>(
                () => inventory.ReleaseReservation(quantity));

            Assert.Equal(200, inventory.AvailableQuantity);
            Assert.Equal(0, inventory.ReservedQuantity);
        }

        [Fact]
        public void ReleaseReservation_WhenInsufficientReservedStockExists_ShouldThrowInvalidOperationException()
        {
            // Arrange
            var inventory = new InventoryItem(Guid.NewGuid(), 200);

            // Act & Assert
            inventory.ReserveStock(50);

            Assert.Throws<InvalidOperationException>(
                () => inventory.ReleaseReservation(70));

            Assert.Equal(150, inventory.AvailableQuantity);
            Assert.Equal(50, inventory.ReservedQuantity);
        }

        [Fact]
        public void ConfirmReservation_WhenSufficientReserveStockExists_ShouldConfirmReservationAndDecreaseReserveStock()
        {
            // Arrange
            var inventory = new InventoryItem(Guid.NewGuid(), 100);

            // Act
            inventory.ReserveStock(50);

            inventory.ConfirmReservation(40);

            // Assert
            Assert.Equal(50, inventory.AvailableQuantity);
            Assert.Equal(10, inventory.ReservedQuantity);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-2)]
        public void ConfirmReservation_WhenQuantityIsZeroOrNegative_ShouldThrowArgumentException(int quantity)
        {
            // Arrange
            var inventory = new InventoryItem(Guid.NewGuid(), 150);

            // Act & Assert
            inventory.ReserveStock(50);

            Assert.Throws<ArgumentException>(
                () => inventory.ConfirmReservation(quantity));

            Assert.Equal(100, inventory.AvailableQuantity);
            Assert.Equal(50, inventory.ReservedQuantity);
        }

        [Fact]
        public void ConfirmReservation_WhenInsufficientReserveStockExists_ShouldThrowInvalidOperationException()
        {
            var inventory = new InventoryItem(Guid.NewGuid(), 50);

            inventory.ReserveStock(30);

            Assert.Throws<InvalidOperationException>(
                () => inventory.ConfirmReservation(50));

            Assert.Equal(20, inventory.AvailableQuantity);
            Assert.Equal(30, inventory.ReservedQuantity);
        }
    }
}
