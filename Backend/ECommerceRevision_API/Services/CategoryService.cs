
using ECommerceRevision_API.DTOs.Category;
using ECommerceRevision_API.Models;
using ECommerceRevision_API.Repositories.Interfaces;
using ECommerceRevision_API.Services.Interfaces;

namespace ECommerceRevision_API.Services;

public class CategoryService : ICategoryService
{
    private readonly ICategoryRepository _categoryRepository;

    public CategoryService(ICategoryRepository categoryRepository)
    {
        _categoryRepository = categoryRepository;
    }

    public async Task<List<CategoryResponseDto>> GetAllAsync()
    {
        var categories = await _categoryRepository.GetAllAsync();

        return categories.Select(category => new CategoryResponseDto
        {
            CategoryId = category.CategoryId,
            CategoryName = category.CategoryName,
            Description = category.Description
        }).ToList();
    }

    public async Task<CategoryResponseDto?> GetByIdAsync(int id)
    {
        var category = await _categoryRepository.GetByIdAsync(id);

        if (category == null)
            return null;

        return MapToResponseDto(category);
    }

    public async Task<CategoryResponseDto> CreateAsync(
        CreateCategoryDto dto)
    {
        var existingCategory =
            await _categoryRepository.GetByNameAsync(dto.CategoryName);

        if (existingCategory != null)
            throw new InvalidOperationException(
                "A category with this name already exists.");

        var category = new Category
        {
            CategoryName = dto.CategoryName.Trim(),
            Description = dto.Description
        };

        await _categoryRepository.AddAsync(category);
        await _categoryRepository.SaveChangesAsync();

        return MapToResponseDto(category);
    }

    public async Task<CategoryResponseDto?> UpdateAsync(
        int id,
        UpdateCategoryDto dto)
    {
        var category = await _categoryRepository.GetByIdAsync(id);

        if (category == null)
            return null;

        var existingCategory =
            await _categoryRepository.GetByNameAsync(dto.CategoryName);

        if (existingCategory != null &&
            existingCategory.CategoryId != id)
        {
            throw new InvalidOperationException(
                "A category with this name already exists.");
        }

        category.CategoryName = dto.CategoryName.Trim();
        category.Description = dto.Description;

        await _categoryRepository.UpdateAsync(category);
        await _categoryRepository.SaveChangesAsync();

        return MapToResponseDto(category);
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var category = await _categoryRepository.GetByIdAsync(id);

        if (category == null)
            return false;

        bool hasProducts =
            await _categoryRepository.HasProductsAsync(id);

        if (hasProducts)
            throw new InvalidOperationException(
                "Cannot delete a category that contains products.");

        await _categoryRepository.DeleteAsync(category);

        return await _categoryRepository.SaveChangesAsync();
    }

    private static CategoryResponseDto MapToResponseDto(
        Category category)
    {
        return new CategoryResponseDto
        {
            CategoryId = category.CategoryId,
            CategoryName = category.CategoryName,
            Description = category.Description
        };
    }
}
