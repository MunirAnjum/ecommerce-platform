using Microsoft.VisualStudio.TestPlatform.ObjectModel.Utilities;
using Moq;
using OrderService.Application.DTOs;
using OrderService.Application.Interfaces;
using OrderService.Application.Outbox;
using OrderService.Domain.Entities;
using OrderService.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace OrderService.UnitTests.Services
{
    public class OrderServiceTests
    {
        // Create mock repositories
        private readonly Mock<IOrderRepository> _orderRepoMock = new();
        private readonly Mock<ICartRepository> _cartRepoMock = new();
        private readonly Mock<IProductServiceClient> _productServiceClientMock = new();
        private readonly Mock<IInventoryServiceClient> _inventoryServiceClientMock = new();
        private readonly Mock<IOutboxRepository> _outboxRepositoryMock = new();
        private readonly Mock<IUnitOfWork> _unitOfWorkMock = new();

        // Create system uder test (sut)
        private OrderService.Application.Services.OrderService CreateSut()
        {
            return new OrderService.Application.Services.OrderService(
                _orderRepoMock.Object,
                _cartRepoMock.Object,
                _productServiceClientMock.Object,
                _inventoryServiceClientMock.Object,
                _outboxRepositoryMock.Object,
                _unitOfWorkMock.Object
                );
        }

        [Fact]
        public async Task CreateAsync_WhenCartDoesNotExist_ShouldThroughException()
        {
            // Arrange
            var userId = Guid.NewGuid();
            var cartId = Guid.NewGuid();

            _cartRepoMock
                .Setup(x => x.GetByIdAsync(cartId))
                .ReturnsAsync((Cart?)null);

            var request = new CreateOrderRequest
            {
                CartId = cartId,
            };

            var sut = CreateSut();

            // Act & Assert
            await Assert.ThrowsAsync<KeyNotFoundException>(
                () => sut.CreateAsync(userId, request));

            // Verify Inventory Reservation never attempted
            _inventoryServiceClientMock.Verify(
                x => x.ReserveStockAsync(
                    It.IsAny<Guid>(),
                    It.IsAny<int>()),
                Times.Never);
        }

        [Fact]
        public async Task CreateAsync_WhenCartBelongsToAnotherUser_SouldThrowUnauthorizedAccessException()
        {
            // Arrange
            var ownerUserId = Guid.NewGuid();
            var requestedUserId = Guid.NewGuid();
            var cartId = Guid.NewGuid();

            var cart = new Cart(ownerUserId);

            _cartRepoMock
                .Setup(x => x.GetByIdAsync(cartId))
                .ReturnsAsync(cart);

            var request = new CreateOrderRequest
            {
                CartId = cartId
            };

            var sut = CreateSut();

            // Act & Assert
            await Assert.ThrowsAsync<UnauthorizedAccessException>(
                () => sut.CreateAsync(requestedUserId, request));

            // Verify that cart items were never retrived
            _cartRepoMock.Verify(
                x => x.GetItemsAsync(cartId),
                Times.Never);

            // Verify inventory reservation never attemped
            _inventoryServiceClientMock.Verify(
                x => x.ReserveStockAsync(
                    It.IsAny<Guid>(),
                    It.IsAny<int>()),
                Times.Never);
        }

        [Fact]
        public async Task CreateAsync_WhenCartIsEmpty_ShouldShowInvalidOperationException()
        {
            // Arrange
            var userId = Guid.NewGuid();
            var cartId = Guid.NewGuid();

            var cart = new Cart(userId);

            _cartRepoMock
                .Setup(x => x.GetByIdAsync(cartId))
                .ReturnsAsync(cart);

            _cartRepoMock
                .Setup(x => x.GetItemsAsync(cart.Id))
                .ReturnsAsync(new List<CartItem>());

            var request = new CreateOrderRequest
            {
                CartId = cartId,
            };

            var sut = CreateSut();

            // Act & Assert
            await Assert.ThrowsAsync<InvalidOperationException>(
                () => sut.CreateAsync(userId, request));

            // Verify porduct service was never called
            _productServiceClientMock.Verify(
                x => x.GetProductByIdAsync(It.IsAny<Guid>()),
                Times.Never);

            // Inventory Reservation was never attempted
            _inventoryServiceClientMock.Verify(
                x => x.ReserveStockAsync(
                    It.IsAny<Guid>(),
                    It.IsAny<int>()),
                Times.Never);
        }

        [Fact]
        public async Task CreateAsync_WhenCartContainValidItems_ShouldCreateOrder()
        {
            // Arrange
            var userId = Guid.NewGuid();
            var cartId = Guid.NewGuid();
            var productId = Guid.NewGuid();

            var cart = new Cart(userId);

            var cartItem = new CartItem(
                cart.Id,
                productId,
                quantity: 2,
                weightInGrams: 250);

            var cartItems = new List<CartItem> { cartItem };

            var product = new ProductInfoResponse
            {
                Id = productId,
                Name = "ProductName",
                Price = 500m,
                IsActive = true
            };

            _cartRepoMock
                .Setup(x => x.GetByIdAsync(cartId))
                .ReturnsAsync(cart);

            _cartRepoMock
                .Setup(x => x.GetItemsAsync(cart.Id))
                .ReturnsAsync(cartItems);

            _productServiceClientMock
                .Setup(x => x.GetProductByIdAsync(productId))
                .ReturnsAsync(product);

            // Execute the transection action
            _unitOfWorkMock
                .Setup(x => x.ExecuteInTransactionAsync(It.IsAny<Func<Task>>()))
                .Returns<Func<Task>>(action => action());

            var sut = CreateSut();

            // Act
            var result = await sut.CreateAsync(userId, new CreateOrderRequest
            {
                CartId = cartId
            });

            // Assert
            Assert.Equal(userId, result.UserId);
            Assert.Equal(1000m, result.TotalAmount);
            Assert.Equal(OrderStatus.Pending, result.Status);
            Assert.Single(result.Items);

            _inventoryServiceClientMock.Verify(
                x => x.ReserveStockAsync(productId, 250 * 2),
                Times.Once);

            _orderRepoMock.Verify(
                x => x.AddAsync(It.IsAny<Order>()),
                Times.Once);

            _outboxRepositoryMock.Verify(
                x => x.AddAsync(It.IsAny<OutboxMessage>()),
                Times.Once);

            _cartRepoMock.Verify(
                x => x.ClearItemsAsync(cart.Id),
                Times.Once);
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public async Task CreateASync_WhenProductIsIvalid_ShouldThrowKeyNotFoundException(bool ProductExists)
        {
            var userId = Guid.NewGuid();
            var cartId = Guid.NewGuid();
            var productId = Guid.NewGuid();

            var cart = new Cart(userId);

            var cartItem = new CartItem(
                cart.Id,
                productId,
                quantity: 3,
                weightInGrams: 250);

            var cartItems = new List<CartItem> { cartItem };

            ProductInfoResponse? product = ProductExists ?
                new ProductInfoResponse
                {
                    Id = productId,
                    Name = "Test walnut",
                    Price = 500m,
                    IsActive = false,
                } : null;

            _cartRepoMock
                .Setup(x => x.GetByIdAsync(cartId))
                .ReturnsAsync(cart);

            _cartRepoMock
                .Setup(x => x.GetItemsAsync(cart.Id))
                .ReturnsAsync(cartItems);

            _productServiceClientMock
                .Setup(x => x.GetProductByIdAsync(productId))
                .ReturnsAsync(product);

            var sut = CreateSut();

            // Act & Assert
            await Assert.ThrowsAsync<KeyNotFoundException>(
                () => sut.CreateAsync(userId, new CreateOrderRequest
                {
                    CartId = cartId
                }));

            // Verify inventory was never reserved
            _inventoryServiceClientMock.Verify(
                x => x.ReleaseStockAsync(productId, It.IsAny<int>()),
                Times.Never);

            // Verify order was never saved
            _orderRepoMock.Verify(
                x => x.AddAsync(It.IsAny<Order>()),
                Times.Never);

            //Verify outbox message was never saved
            _outboxRepositoryMock.Verify(
                x => x.
                AddAsync(It.IsAny<OutboxMessage>()),
                Times.Never);

            // Verify cart was never cleared
            _cartRepoMock.Verify(
                x => x.ClearItemsAsync(cart.Id),
                Times.Never);
        }

        [Fact]
        public async Task CreateAsync_WhenWeightIsInvalid_ShouldThrowInvalidOperationException()
        {
            // Arrange
            var userId = Guid.NewGuid();
            var cartId = Guid.NewGuid();
            var productId = Guid.NewGuid();

            var cart = new Cart(userId);

            var cartItem = new CartItem(
                cart.Id,
                productId,
                quantity: 2,
                weightInGrams: 400);

            var cartItems = new List<CartItem> { cartItem };

            var product = new ProductInfoResponse
            {
                Id = productId,
                Name = "Test Product",
                Price = 500m,
                IsActive = true
            };

            _cartRepoMock
                .Setup(x => x.GetByIdAsync(cartId))
                .ReturnsAsync(cart);

            _cartRepoMock
                .Setup(x => x.GetItemsAsync(cart.Id))
                .ReturnsAsync(cartItems);

            _productServiceClientMock
                .Setup(x => x.GetProductByIdAsync(productId))
                .ReturnsAsync(product);

            var sut = CreateSut();

            // Act & Assert
            await Assert.ThrowsAsync<InvalidOperationException>(
                () => sut.CreateAsync(userId, new CreateOrderRequest
                {
                    CartId = cartId
                }));

            // Assert that inventory was not saved
            _inventoryServiceClientMock.Verify(
                x => x.ReserveStockAsync(productId, It.IsAny<int>()),
                Times.Never);

            // Assert that order was not saved
            _orderRepoMock.Verify(
                x => x.AddAsync(It.IsAny<Order>()),
                Times.Never);

            // Assert that outbox event was not saved
            _outboxRepositoryMock.Verify(
                x => x.AddAsync(It.IsAny<OutboxMessage>()),
                Times.Never);
        }

        [Fact]
        public async Task CreateAsync_WhenWeightIs500Grams_ShouldCalculateCorrectTotalAmount()
        {
            // Arrange
            var userId = Guid.NewGuid();
            var cartId = Guid.NewGuid();
            var productId = Guid.NewGuid();
            var orderId = Guid.NewGuid();

            var cart = new Cart(userId);

            var cartItem = new CartItem(
                cart.Id,
                productId,
                quantity: 2,
                weightInGrams: 500);

            var cartItems = new List<CartItem> { cartItem };

            var product = new ProductInfoResponse
            {
                Id = productId,
                Name = "TestName",
                Price = 1000m,
                IsActive = true
            };

            _cartRepoMock
                .Setup(x => x.GetByIdAsync(cartId))
                .ReturnsAsync(cart);

            _cartRepoMock
                .Setup(x => x.GetItemsAsync(cart.Id))
                .ReturnsAsync(cartItems);

            _productServiceClientMock
                .Setup(x => x.GetProductByIdAsync(productId))
                .ReturnsAsync(product);

            _unitOfWorkMock
                .Setup(x => x.ExecuteInTransactionAsync(It.IsAny<Func<Task>>()))
                .Returns<Func<Task>>(action => action());

            var request = new CreateOrderRequest
            {
                CartId = cartId
            };

            var sut = CreateSut();

            // Act & Assert
            var result = await sut.CreateAsync(userId, request);

            Assert.NotNull(result);
            Assert.Equal(1000, product.Price);
            Assert.Equal(4000, result.TotalAmount);
            Assert.Equal(1, result.Items.Count);
            Assert.Equal(500, result.Items[0].WeightInGrams);
            Assert.Equal(2, result.Items[0].Quantity);

            _inventoryServiceClientMock.Verify(
                x => x.ReserveStockAsync(productId, 1000),
                Times.Once);
        }

        [Fact]
        public async Task CreateAsync_WhenSecondStockReservationFailed_ShouldReleaseFirstReservationStock()
        {
            // Arrange
            var userId = Guid.NewGuid();
            var cartId = Guid.NewGuid();

            var productId1 = Guid.NewGuid();
            var productId2 = Guid.NewGuid();

            var cart = new Cart(userId);

            var cartItem1 = new CartItem(
                cart.Id,
                productId1,
                quantity: 2,
                weightInGrams: 250);

            var cartItem2 = new CartItem(
                cart.Id,
                productId2,
                quantity: 2,
                weightInGrams: 250);

            var cartItems = new List<CartItem> { cartItem1, cartItem2 };

            var product1 = new ProductInfoResponse
            {
                Id = productId1,
                Name = "TestName1",
                Price = 600m,
                IsActive = true
            };

            var product2 = new ProductInfoResponse
            {
                Id = productId2,
                Name = "TestName2",
                Price = 500m,
                IsActive = true
            };

            _cartRepoMock
                .Setup(x => x.GetByIdAsync(cartId))
                .ReturnsAsync(cart);

            _cartRepoMock
                .Setup(x => x.GetItemsAsync(cart.Id))
                .ReturnsAsync(cartItems);

            _productServiceClientMock
                .Setup(x => x.GetProductByIdAsync(productId1))
                .ReturnsAsync(product1);

            _productServiceClientMock
                .Setup(x => x.GetProductByIdAsync(productId2))
                .ReturnsAsync(product2);

            // First reservation succeeds
            _inventoryServiceClientMock
                .Setup(x => x.ReserveStockAsync(productId1, 500))
                .Returns(Task.CompletedTask);

            // Second reservation fails
            _inventoryServiceClientMock
                .Setup(x => x.ReserveStockAsync(productId2, 500))
                .ThrowsAsync(new InvalidOperationException("Insufficient Stock"));

            var sut = CreateSut();

            // Act & Assert
            await Assert.ThrowsAsync<InvalidOperationException>(
                () => sut.CreateAsync(userId, new CreateOrderRequest
                {
                    CartId = cartId
                }));

            // First release succeed
            _inventoryServiceClientMock.Verify(
                x => x.ReleaseStockAsync(productId1, 500),
                Times.Once);

            // Second release failed
            _inventoryServiceClientMock.Verify(
                x => x.ReleaseStockAsync(productId2, It.IsAny<int>()),
                Times.Never);

            _orderRepoMock.Verify(
                x => x.AddAsync(It.IsAny<Order>()),
                Times.Never);

            _outboxRepositoryMock.Verify(
                x => x.AddAsync(It.IsAny<OutboxMessage>()),
                Times.Never);

            _cartRepoMock.Verify(
                x => x.ClearItemsAsync(cart.Id),
                Times.Never);
        }

        [Fact]
        public async Task CreateAsync__WhenDatabaseTransactionFails_ShouldReleaseAllReservedStock()
        {
            // Arrange
            var userId = Guid.NewGuid();
            var cartId = Guid.NewGuid();

            var productId1 = Guid.NewGuid();
            var productId2 = Guid.NewGuid();

            var cart = new Cart(userId);

            var cartItem1 = new CartItem(
                cart.Id,
                productId1,
                quantity: 2,
                weightInGrams: 250);

            var cartItem2 = new CartItem(
                cart.Id,
                productId2,
                quantity: 2,
                weightInGrams: 250);

            var cartItems = new List<CartItem> { cartItem1, cartItem2 };

            var product1 = new ProductInfoResponse
            {
                Id = productId1,
                Name = "TestName1",
                Price = 600m,
                IsActive = true
            };

            var product2 = new ProductInfoResponse
            {
                Id = productId2,
                Name = "TestName2",
                Price = 500m,
                IsActive = true
            };

            _cartRepoMock
                .Setup(x => x.GetByIdAsync(cartId))
                .ReturnsAsync(cart);

            _cartRepoMock
                .Setup(x => x.GetItemsAsync(cart.Id))
                .ReturnsAsync(cartItems);

            _productServiceClientMock
                .Setup(x => x.GetProductByIdAsync(productId1))
                .ReturnsAsync(product1);

            _productServiceClientMock
                .Setup(x => x.GetProductByIdAsync(productId2))
                .ReturnsAsync(product2);

            // First reservation succeeds
            _inventoryServiceClientMock
                .Setup(x => x.ReserveStockAsync(productId1, 500))
                .Returns(Task.CompletedTask);

            // Second reservation fails
            _inventoryServiceClientMock
                .Setup(x => x.ReserveStockAsync(productId2, 500))
                .Returns(Task.CompletedTask);

            _unitOfWorkMock
                .Setup(x => x.ExecuteInTransactionAsync(It.IsAny<Func<Task>>()))
                .ThrowsAsync(new Exception("Database transaction failed"));

            var sut = CreateSut();

            // Act & Assert
            await Assert.ThrowsAsync<Exception>(
                () => sut.CreateAsync(userId, new CreateOrderRequest
                {
                    CartId = cartId
                }));

            // Assert order was not saved
            _orderRepoMock.Verify(
                x => x.AddAsync(It.IsAny<Order>()),
                Times.Never());

            _outboxRepositoryMock.Verify(
                x => x.AddAsync(It.IsAny<OutboxMessage>()),
                Times.Never);

            _cartRepoMock.Verify(
                x => x.ClearItemsAsync(cart.Id),
                Times.Never);
        }

        // Cancel Order test

        [Fact]
        public async Task CancelAsync_WhenOrderIsPending_ShouldReleaseReservedStockAndOrderCancel()
        {
            // Arrange
            var userId = Guid.NewGuid();
            var productId1 = Guid.NewGuid();
            var productId2 = Guid.NewGuid();

            var order = new Order(userId, 5000m);

            var item1 = new OrderItem(
                productId1,
                "Organic Apricot",
                1000m,
                2,
                weightInGrams: 250);

            var item2 = new OrderItem(
                productId2,
                "Organic Walnut",
                2000m,
                1,
                weightInGrams: 500);

            item1.SetOrderId(order.Id);
            item2.SetOrderId(order.Id);

            order.Items.Add(item1);
            order.Items.Add(item2);

            _orderRepoMock
                .Setup(x => x.GetByIdAsync(order.Id))
                .ReturnsAsync(order);

            var sut = CreateSut();

            // Act & Assert
            var result = await sut.CancelAsync(
                userId,
                order.Id,
                isAdmin: false
                );

            // Assert order was cancelled
            Assert.Equal(OrderStatus.Cancelled, result.Status);

            // Assert reserved stock was released
            _inventoryServiceClientMock.Verify(
                x => x.ReleaseStockAsync(productId1, 500),
                Times.Once);

            _inventoryServiceClientMock.Verify(
                x => x.ReleaseStockAsync(productId2, 500),
                Times.Once);

            // Assert order was updated
            _orderRepoMock.Verify(
                x => x.UpdateAsync(order),
                Times.Once);
        }

        [Fact]
        public async Task CancelAsync_WhenOrderBelongsToAnotherUser_ShouldThrowUnauthorizedException()
        {
            var ownerUserId = Guid.NewGuid();
            var productId = Guid.NewGuid();
            var requestingUserId = Guid.NewGuid();

            var order = new Order(ownerUserId, 2000m);

            var item = new OrderItem(
                productId,
                "TestName",
                500m,
                2,
                weightInGrams: 250);

            item.SetOrderId(order.Id);

            order.Items.Add(item);

            _orderRepoMock
                .Setup(x => x.GetByIdAsync(order.Id))
                .ReturnsAsync(order);

            var sut = CreateSut();

            // Act & Assert
            await Assert.ThrowsAsync<UnauthorizedAccessException>(
                () => sut.CancelAsync(requestingUserId, order.Id, isAdmin: false));

            _inventoryServiceClientMock.Verify(
                x => x.ReleaseStockAsync(productId, 500),
                Times.Never);

            _orderRepoMock.Verify(
                x => x.UpdateAsync(order),
                Times.Never);
        }

        [Fact]
        public async Task CancelStatus_WhenOrderIsShipped_ShouldThrowInvalidOperationException()
        {
            var userId = Guid.NewGuid();
            var ownerUserId = Guid.NewGuid();
            var productId = Guid.NewGuid();

            var order = new Order(ownerUserId, 2000m);

            var item = new OrderItem(
                productId,
                "TestName",
                500m,
                2,
                weightInGrams: 250);

            item.SetOrderId(order.Id);

            order.Items.Add(item);

            _orderRepoMock
                .Setup(x => x.GetByIdAsync(order.Id))
                .ReturnsAsync(order);

            order.Confirm();
            order.Process();
            order.Ship();

            var sut = CreateSut();

            // Act & Assert
            Assert.Equal(OrderStatus.Shipped, order.Status);

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => sut.CancelAsync(userId, order.Id, isAdmin: true));

            _orderRepoMock.Verify(
                x => x.UpdateAsync(order),
                Times.Never);

            _inventoryServiceClientMock.Verify(
                x => x.ReleaseStockAsync(productId, 500),
                Times.Never);
        }

        [Fact]
        public async Task ConfirmPaymentAsync_WhenOrderIsPending_ShouldConfirmStockAndUpdateOrder()
        {
            var userId = Guid.NewGuid();
            var productId1 = Guid.NewGuid();
            var productId2 = Guid.NewGuid();

            var order = new Order(userId, 2000m);

            var item1 = new OrderItem(
                productId1,
                "Almond",
                1000m,
                2,
                weightInGrams: 250);

            var item2 = new OrderItem(
                productId2,
                "apricot",
                500m,
                2,
                weightInGrams: 500);

            item1.SetOrderId(order.Id);
            item2.SetOrderId(order.Id);

            order.Items.Add(item1);
            order.Items.Add(item2);

            _orderRepoMock
                .Setup(x => x.GetByIdAsync(order.Id))
                .ReturnsAsync(order);

            var sut = CreateSut();

            // Act & Assert
            var result =await sut.ConfirmPaymentAsync(order.Id);

            // Assert order status updated
            Assert.Equal(OrderStatus.Confirmed, result.Status);

            // Assert confirm stock
            _inventoryServiceClientMock.Verify(
                x => x.ConfirmStockAsync(productId1, 500),
                Times.Once);

            _inventoryServiceClientMock.Verify(
                x => x.ConfirmStockAsync(productId2, 1000),
                Times.Once);

            _orderRepoMock.Verify(
                x => x.UpdateAsync(order),
                Times.Once);
        }

        [Fact]
        public async Task AcceptCashOnDeliveryAsync_WhenOrderIsPending_ShouldConfirmStockAndUpdateOrder()
        {
            var userId = Guid.NewGuid();
            var productId = Guid.NewGuid();

            var order = new Order(userId, 1000m);

            var item = new OrderItem(
                productId,
                "ProductName",
                500m,
                2,
                weightInGrams: 250);

            item.SetOrderId(order.Id);

            order.Items.Add(item);

            _orderRepoMock
                .Setup(x => x.GetByIdAsync(order.Id))
                .ReturnsAsync(order);

            var sut = CreateSut();

            // Act & Asert
            var resutl = await sut.AcceptCashOnDeliveryAsync(order.Id);

            Assert.Equal(OrderStatus.Confirmed, order.Status);

            _inventoryServiceClientMock.Verify(
                x => x.ConfirmStockAsync(productId, 500),
                Times.Once);

            _orderRepoMock.Verify(
                x => x.UpdateAsync(order),
                Times.Once);
        }

        [Theory]
        [InlineData(OrderStatus.Pending, OrderStatus.Confirmed)]
        [InlineData(OrderStatus.Confirmed, OrderStatus.Processing)]
        [InlineData(OrderStatus.Processing, OrderStatus.Shipped)]
        [InlineData(OrderStatus.Shipped, OrderStatus.Delivered)]

        public async Task UpdateStatusAsync_WhenValidTransitionRequested_ShouldUpdateOrderStatus(
            OrderStatus initialStatus,
            OrderStatus requestedStatus)
        {
            var userId = Guid.NewGuid();

            var order = new Order(userId, 2000m);

            // Prepare order in the required status
            if(initialStatus >= OrderStatus.Confirmed)
            {
                order.Confirm();
            }

            if(initialStatus >= OrderStatus.Processing)
            {
                order.Process();
            }

            if(initialStatus >= OrderStatus.Shipped)
            {
                order.Ship();
            }

            _orderRepoMock
                .Setup(x => x.GetByIdAsync(order.Id))
                .ReturnsAsync(order);

            _unitOfWorkMock
                .Setup(x => x.ExecuteInTransactionAsync(It.IsAny<Func<Task>>()))
                .Returns<Func<Task>>(action => action());

            var sut = CreateSut();

            // Act
            var result = await sut.UpdateStatusAsync(order.Id, new UpdateOrderStatusRequest
            {
                Status = requestedStatus
            });

            // Assert
            Assert.Equal(requestedStatus, result.Status);

            _orderRepoMock.Verify(
                x => x.UpdateAsync(order),
                Times.Once);

            if(requestedStatus == OrderStatus.Shipped ||  requestedStatus == OrderStatus.Delivered)
            {
                _outboxRepositoryMock.Verify(
                    x => x.AddAsync(It.IsAny<OutboxMessage>()),
                    Times.Once);
            }

            else
            {
                _outboxRepositoryMock.Verify(
                    x => x.AddAsync(It.IsAny<OutboxMessage>()),
                    Times.Never);
            }
        }

        [Fact]
        public async Task GetByIdForAdminAsync_WhenOrderExists_ShouldRenderOrder()
        {
            // Arrange
            var userId = Guid.NewGuid();
            var productId = Guid.NewGuid();

            var order = new Order(userId, 1000m);

            var item = new OrderItem(
                productId,
                "ProductName",
                500m,
                2,
                weightInGrams: 250);

            item.SetOrderId(order.Id);
            order.Items.Add(item);

            _orderRepoMock
                .Setup(x => x.GetByIdAsync(order.Id))
                .ReturnsAsync(order);

            var sut = CreateSut();

            // Act & Assert
            var result = await sut.GetByIdForAdminAsync(order.Id);

            Assert.NotNull(result);
            Assert.Equal(order.Id, result.Id);
            Assert.Equal(1000m, result.TotalAmount);

            Assert.Equal(productId, result.Items[0].ProductId);

            _orderRepoMock.Verify(
                x => x.GetByIdAsync(order.Id),
                Times.Once);
        }
    }
}