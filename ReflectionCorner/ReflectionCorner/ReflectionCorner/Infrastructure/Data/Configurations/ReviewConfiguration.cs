using ReflectionCorner.Modules.Reviews.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ReflectionCorner.Models;

namespace ReflectionCorner.Infrastructure.Data.Configurations;

internal sealed class ReviewConfiguration : IEntityTypeConfiguration<Review>
{
    public void Configure(EntityTypeBuilder<Review> builder)
    {
        // Indexes for search performance
        builder.HasIndex(r => r.Title);
        builder.HasIndex(r => r.Type);
        builder.HasIndex(r => r.IsPublic);

        builder.HasOne(r => r.CustomReviewType)
            .WithMany()
            .HasForeignKey(r => r.CustomReviewTypeId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
