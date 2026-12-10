using ProductService.Domain.Entities;

namespace ProductService.Application.Interfaces;
public interface ICategoryRepository
{
    Task<Category?> GetByIdAsync(Guid id);

    Task<List<Category>> GetAllAsync();

    Task AddAsync(Category category);

    Task UpdateAsync(Category category);

    Task DeleteAsync(Category category);
}

