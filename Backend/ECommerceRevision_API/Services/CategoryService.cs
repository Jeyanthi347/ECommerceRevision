
using ECommerceRevision_API.Data;
using ECommerceRevision_API.Interfaces;
using ECommerceRevision_API.Models;
using Microsoft.EntityFrameworkCore;

namespace ECommerceRevision_API.Services;

public class CategoryService : ICategoryService
{
    private readonly ApplicationDbContext _context;

    public CategoryService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<Category>> GetAllCategoriesAsync()
    {
        return await _context.Categories
            .AsNoTracking()
            .ToListAsync();
    }
}
