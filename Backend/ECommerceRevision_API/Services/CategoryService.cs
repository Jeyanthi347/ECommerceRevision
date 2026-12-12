
using ECommerceRevision_API.DTOs.Category;
using ECommerceRevision_API.Models;
using ECommerceRevision_API.Repositories.Interfaces;
using ECommerceRevision_API.Services.Interfaces;

namespace ECommerceRevision_API.Services;

public class CategoryService : ICategoryService
{
    private readonly ICategoryRepository _categoryRepository;
    private readonly ILogger<CategoryService> _logger;

    public CategoryService(
        ICategoryRepository categoryRepository,
        ILogger<CategoryService> logger)
    {
        _categoryRepository = categoryRepository;
        _logger = logger;
    }

    // Get all categories
    public async Task<List<CategoryResponseDto>> GetAllAsync()
    {
        _logger.LogInformation(
            "Retrieving all categories.");

        var categories = await _categoryRepository.GetAllAsync();

        _logger.LogInformation(
            "Retrieved {CategoryCount} categories.",
            categories.Count);

        return categories.Select(category => new CategoryResponseDto
        {
            CategoryId = category.CategoryId,
            CategoryName = category.CategoryName,
            Description = category.Description
        }).ToList();
    }

    // Get category by ID
    public async Task<CategoryResponseDto?> GetByIdAsync(int id)
    {
        _logger.LogInformation(
            "Retrieving category. CategoryId: {CategoryId}",
            id);

        var category = await _categoryRepository.GetByIdAsync(id);

        if (category == null)
        {
            _logger.LogWarning(
                "Category not found. CategoryId: {CategoryId}",
                id);

            return null;
        }

        return MapToResponseDto(category);
    }

    // Create a new category
    public async Task<CategoryResponseDto> CreateAsync(
        CreateCategoryDto dto)
    {
        _logger.LogInformation(
            "Creating category.");

        var existingCategory =
            await _categoryRepository.GetByNameAsync(dto.CategoryName);

        if (existingCategory != null)
        {
            _logger.LogWarning(
                "Category creation rejected because the category name already exists.");

            throw new InvalidOperationException(
                "A category with this name already exists.");
        }

        var category = new Category
        {
            CategoryName = dto.CategoryName.Trim(),
            Description = dto.Description
        };

        await _categoryRepository.AddAsync(category);
        await _categoryRepository.SaveChangesAsync();

        _logger.LogInformation(
            "Category created successfully. CategoryId: {CategoryId}",
            category.CategoryId);

        return MapToResponseDto(category);
    }

    // Update an existing category
    public async Task<CategoryResponseDto?> UpdateAsync(
        int id,
        UpdateCategoryDto dto)
    {
        _logger.LogInformation(
            "Updating category. CategoryId: {CategoryId}",
            id);

        var category = await _categoryRepository.GetByIdAsync(id);

        if (category == null)
        {
            _logger.LogWarning(
                "Category update failed because the category was not found. CategoryId: {CategoryId}",
                id);

            return null;
        }

        var existingCategory =
            await _categoryRepository.GetByNameAsync(dto.CategoryName);

        if (existingCategory != null &&
            existingCategory.CategoryId != id)
        {
            _logger.LogWarning(
                "Category update rejected because the category name already exists.");

            throw new InvalidOperationException(
                "A category with this name already exists.");
        }

        category.CategoryName = dto.CategoryName.Trim();
        category.Description = dto.Description;

        await _categoryRepository.UpdateAsync(category);
        await _categoryRepository.SaveChangesAsync();

        _logger.LogInformation(
            "Category updated successfully. CategoryId: {CategoryId}",
            id);

        return MapToResponseDto(category);
    }

    // Delete a category
    public async Task<bool> DeleteAsync(int id)
    {
        _logger.LogInformation(
            "Deleting category. CategoryId: {CategoryId}",
            id);

        var category = await _categoryRepository.GetByIdAsync(id);

        if (category == null)
        {
            _logger.LogWarning(
                "Category deletion failed because the category was not found. CategoryId: {CategoryId}",
                id);

            return false;
        }

        bool hasProducts =
            await _categoryRepository.HasProductsAsync(id);

        if (hasProducts)
        {
            _logger.LogWarning(
                "Category deletion rejected because products are associated with it. CategoryId: {CategoryId}",
                id);

            throw new InvalidOperationException(
                "Cannot delete a category that contains products.");
        }

        await _categoryRepository.DeleteAsync(category);

        bool isDeleted =
            await _categoryRepository.SaveChangesAsync();

        if (isDeleted)
        {
            _logger.LogInformation(
                "Category deleted successfully. CategoryId: {CategoryId}",
                id);
        }
        else
        {
            _logger.LogWarning(
                "Category deletion did not save any changes. CategoryId: {CategoryId}",
                id);
        }

        return isDeleted;
    }

    // Convert Category entity into CategoryResponseDto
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
