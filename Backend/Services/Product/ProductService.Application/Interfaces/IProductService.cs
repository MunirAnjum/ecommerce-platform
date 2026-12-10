using ProductService.Application.DTOs;

namespace ProductService.Application.Interfaces;
 public interface IProductService
 {
    Task<ProductResponse?> GetByIdAsync(Guid id);

    Task<List<ProductResponse>> GetAllAsync();

    Task<ProductResponse> CreateAsync(CreateProductRequest request);

    Task<ProductResponse?> UpdateAsync(Guid id, UpdateProductRequest request);

    Task<bool> DeleteAsync(Guid id);
 }

