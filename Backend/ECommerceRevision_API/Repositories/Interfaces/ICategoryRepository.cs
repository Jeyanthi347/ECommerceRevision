
using ECommerceRevision_API.Models;

namespace ECommerceRevision_API.Repositories.Interfaces;

public interface ICategoryRepository
{
    Task<List<Category>> GetAllAsync();

    Task<Category?> GetByIdAsync(int id);

    Task<Category?> GetByNameAsync(string categoryName);

    Task<bool> HasProductsAsync(int categoryId);

    Task AddAsync(Category category);

    Task UpdateAsync(Category category);

    Task DeleteAsync(Category category);

    Task<bool> SaveChangesAsync();
}
