
using ECommerceRevision_API.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ECommerceRevision_API.Configurations;

public class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        // Primary key
        builder.HasKey(product => product.ProductId);

        // Product name
        builder.Property(product => product.ProductName)
            .IsRequired()
            .HasMaxLength(150);

        // Description
        builder.Property(product => product.Description)
            .HasMaxLength(1000);

        // Unique SKU
        builder.Property(product => product.SKU)
            .IsRequired()
            .HasMaxLength(50);

        builder.HasIndex(product => product.SKU)
            .IsUnique();

        // Price
        builder.Property(product => product.Price)
            .HasPrecision(18, 2);

        // Stock quantity
        builder.Property(product => product.StockQuantity)
            .IsRequired()
            .HasDefaultValue(0);

        // Active status
        builder.Property(product => product.IsActive)
            .IsRequired()
            .HasDefaultValue(true);

        // Creation date
        builder.Property(product => product.CreatedAt)
            .IsRequired();

        // Category relationship: One-to-Many
        builder.HasOne(product => product.Category)
            .WithMany(category => category.Products)
            .HasForeignKey(product => product.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
