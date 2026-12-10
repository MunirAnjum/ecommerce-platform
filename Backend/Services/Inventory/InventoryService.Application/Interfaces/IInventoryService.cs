using InventoryService.Application.DTOs;

namespace InventoryService.Application.Interfaces;
public interface IInventoryService
{
    Task<InventoryResponse> CreateAsync(CreateInventoryRequest request);

    Task<InventoryResponse> GetByProductIdAsync(Guid productId);

    Task<List<InventoryResponse>> GetAllAsync();

    Task<InventoryResponse> AddStockAsync(Guid productId, UpdateStockQuantity request);

    Task<InventoryResponse> ReserveStockAsync(Guid productId, ReserveStockRequest request);

    Task<InventoryResponse> ReleaseStockAsync(Guid productId, ReserveStockRequest request);

    Task<InventoryResponse> ConfirmReservationAsync(Guid productId, ReserveStockRequest request);
}