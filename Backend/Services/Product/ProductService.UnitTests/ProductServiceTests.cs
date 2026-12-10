using Moq;
using ProductService.Application.DTOs;
using ProductService.Application.Interfaces;
using ProductService.Domain.Entities;
using System;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace ProductService.UnitTests;

public class ProductServiceTests
{
    private readonly Mock<IProductRepository> _productRepoMock = new();
    private readonly Mock<ICategoryRepository> _categoryRepoMock = new();
    private readonly Mock<IRedisCacheService> _redisMock = new();
    private readonly Mock<IImageStorageService> _imageStorageMock = new();

    private ProductService.Application.Services.ProductService CreateSut()
    {
        return new ProductService.Application.Services.ProductService(
            _productRepoMock.Object,
            _categoryRepoMock.Object,
            _redisMock.Object,
            _imageStorageMock.Object);
    }


    [Fact]
    public async Task CreateAsync_WithImageUrl_PersistsAndReturnsImageUrl()
    {
        // Arrange

        // 1. Create a category ID
        var catId = Guid.NewGuid();

        // 2. Prepare a fake category
        var category = new Category("Dry Fruits", "Baltistan specialty fruits");

        // 3. Tell Moq to return the category
        _categoryRepoMock
            .Setup(x => x.GetByIdAsync(catId))
            .ReturnsAsync(category);

        // 4. Capture the product passed to AddAsync
        Product? capturedProduct = null;

        _productRepoMock
            .Setup(x => x.AddAsync(It.IsAny<Product>()))
            .Callback<Product>(p => capturedProduct = p)
            .Returns(Task.CompletedTask);

        // 5. Create the actual ProductService
        var sut = CreateSut();

        // 6. Prepare the product request
        var request = new CreateProductRequest
        {
            Name = "Halman Apricot",
            Description = "A-grade dried fruit",
            Price = 1250m,
            CategoryId = catId,
            ImageUrl = "https://res.cloudinary.com/demo/image/upload/sample.jpg",
            ImagePublicId = "sample"
        };

        // Act

        // 7. Execute the actual method
        var result = await sut.CreateAsync(request);

        // Assert

        // 8. Check the returned response
        Assert.NotNull(result);
        Assert.Equal(request.Name, result.Name);
        Assert.Equal(request.ImageUrl, result.ImageUrl);

        // 9. Check the product passed to the repository
        Assert.NotNull(capturedProduct);
        Assert.Equal(request.Name, capturedProduct!.Name);
        Assert.Equal(request.Description, capturedProduct.Discription);
        Assert.Equal(request.Price, capturedProduct.Price);
        Assert.Equal(request.CategoryId, capturedProduct.CategoryId);
        Assert.Equal(request.ImageUrl, capturedProduct.ImageUrl);
        Assert.Equal(request.ImagePublicId, capturedProduct.ImagePublicId);

        // 10. Verify repository was called exactly once
        _productRepoMock.Verify(
            x => x.AddAsync(It.IsAny<Product>()),
            Times.Once);

        // 11. Verify category was checked exactly once
        _categoryRepoMock.Verify(
            x => x.GetByIdAsync(catId),
            Times.Once);

        // 12. Verify product-list cache was invalidated
        _redisMock.Verify(
            x => x.RemoveAsync("products:all"),
            Times.Once);
    }

    [Fact]
    public async Task UpdateAsync_WhenImageReplaced_CleansUpOldImageFromCloudinary()
    {
        // Arrange
        var prodId = Guid.NewGuid();
        var oldPublicId = "old_public_id";
        var existingProduct = new Product(
            "Old Apricot", "Old desc", 1000m, Guid.NewGuid(),
            "https://res.cloudinary.com/demo/image/upload/old.jpg", oldPublicId);

        _productRepoMock.Setup(x => x.GetByIdAsync(prodId)).ReturnsAsync(existingProduct);
        _imageStorageMock.Setup(x => x.DeleteImageAsync(oldPublicId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var sut = CreateSut();
        var newPublicId = "new_public_id";
        var request = new UpdateProductRequest
        {
            Name = "New Apricot",
            Description = "New desc",
            Price = 1100m,
            ImageUrl = "https://res.cloudinary.com/demo/image/upload/new.jpg",
            ImagePublicId = newPublicId
        };

        // Act
        var result = await sut.UpdateAsync(prodId, request);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(request.ImageUrl, result!.ImageUrl);
        _imageStorageMock.Verify(x => x.DeleteImageAsync(oldPublicId, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_WhenCategoryDoesNotExist_ShouldThrowException()
    {
        // Arrange
        var categoryId = Guid.NewGuid();

        _categoryRepoMock
            .Setup(x => x.GetByIdAsync(categoryId))
            .ReturnsAsync((Category?)null);

        var request = new CreateProductRequest
        {
            Name = "Halman Apricot",
            Description = "Organic dried apricots",
            Price = 1200m,
            CategoryId = categoryId
        };

        var sut = CreateSut();

        // Act & Assert
        await Assert.ThrowsAsync<KeyNotFoundException>(
            () => sut.CreateAsync(request));

        // Verify
        _productRepoMock.Verify(
            x => x.AddAsync(It.IsAny<Product>()),
            Times.Never);

        _redisMock.Verify(
            x => x.RemoveAsync("products:all"),
            Times.Never);
    }

    [Fact]
    public async Task CreateAsync_WhenProductDoesNotExist_ShouldReturnNull()
    {
        //Arrange

        var productId = Guid.NewGuid();

        _productRepoMock
            .Setup(x => x.GetByIdAsync(productId))
            .ReturnsAsync((Product?)null);

        var request = new UpdateProductRequest
        {
            Name = "Update Appricot",
            Description = "Update Discription",
            Price = 500m
        };

        var sut = CreateSut();

        //Act
        var result = await sut.UpdateAsync(productId, request);

        //Assert
        Assert.Null(result);

        //Verify repository update was never called
        _productRepoMock.Verify(
            x => x.UpdateAsync(It.IsAny<Product>()),
            Times.Never);

        // Verify cloudnary cleanup was never called
        _imageStorageMock.Verify(
            x => x.DeleteImageAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);

        // Verify Redis cache was never called
        _redisMock.Verify(
            x => x.RemoveAsync(It.IsAny<string>()),
            Times.Never);
    }

}
