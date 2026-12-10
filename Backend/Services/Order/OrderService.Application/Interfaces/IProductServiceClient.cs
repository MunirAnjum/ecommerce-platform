using OrderService.Application.DTOs;
namespace OrderService.Application.Interfaces;
public interface IProductServiceClient
{
    Task<ProductInfoResponse?> GetProductByIdAsync(Guid productId);
}
