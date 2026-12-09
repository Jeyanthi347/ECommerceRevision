
namespace ECommerceRevision_API.DTOs.Product;

public class ProductPagedResponseDto
{
    public List<ProductResponseDto> Products { get; set; } = new();

    public int PageNumber { get; set; }

    public int PageSize { get; set; }

    public int TotalRecords { get; set; }

    public int TotalPages { get; set; }

    public bool HasPreviousPage { get; set; }

    public bool HasNextPage { get; set; }
}
