
namespace ECommerceRevision_API.DTOs.Product;

public class ProductSearchDto
{
    // Search by product name or SKU.
    public string? SearchTerm { get; set; }

    // Filter by category.
    public int? CategoryId { get; set; }

    // Minimum product price.
    public decimal? MinPrice { get; set; }

    // Maximum product price.
    public decimal? MaxPrice { get; set; }

    // Sorting options: name, price.
    public string? SortBy { get; set; }

    // Sorting direction: asc or desc.
    public string SortOrder { get; set; } = "asc";

    // Pagination.
    public int PageNumber { get; set; } = 1;

    public int PageSize { get; set; } = 10;
}
