
using ECommerceRevision_API.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ECommerceRevision_API.Configurations;

public class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    public void Configure(EntityTypeBuilder<Category> builder)
    {
        builder.HasKey(category => category.CategoryId);

        builder.Property(category => category.CategoryName)
            .IsRequired()
            .HasMaxLength(100);

        builder.HasIndex(category => category.CategoryName)
            .IsUnique();

        builder.Property(category => category.Description)
            .HasMaxLength(500);
    }
}
