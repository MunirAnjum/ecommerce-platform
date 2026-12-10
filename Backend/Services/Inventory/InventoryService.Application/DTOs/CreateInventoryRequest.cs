namespace InventoryService.Application.DTOs;
public class CreateInventoryRequest
{
    public Guid ProductId { get; set; }

    public int InitialQuantity { get; set; }
}
