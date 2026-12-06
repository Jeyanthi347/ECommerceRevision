
using ECommerceRevision_API.Models;

namespace ECommerceRevision_API.Interfaces;

public interface ICategoryService
{
    Task<List<Category>> GetAllCategoriesAsync();
}
