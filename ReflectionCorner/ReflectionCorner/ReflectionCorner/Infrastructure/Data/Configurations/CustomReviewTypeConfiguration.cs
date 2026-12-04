using ReflectionCorner.Modules.ReviewTypes.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ReflectionCorner.Models;

namespace ReflectionCorner.Infrastructure.Data.Configurations;

internal sealed class CustomReviewTypeConfiguration : IEntityTypeConfiguration<CustomReviewType>
{
    public void Configure(EntityTypeBuilder<CustomReviewType> builder)
    {
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).UseIdentityAlwaysColumn();
        builder.Property(e => e.Name).HasMaxLength(50).IsRequired();
        builder.Property(e => e.Description).HasMaxLength(200);
        builder.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");

        builder.HasOne(e => e.User)
            .WithMany()
            .HasForeignKey(e => e.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
