using Microsoft.EntityFrameworkCore;
using ReflectionCorner.Modules.Reviews.Models;
using ReflectionCorner.Modules.ReviewTypes.Models;
using ReflectionCorner.Modules.Accounts.Models;
using ReflectionCorner.Models;

namespace ReflectionCorner.Infrastructure.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<User> Users { get; set; }
        public DbSet<Review> Reviews { get; set; }
        public DbSet<CustomReviewType> CustomReviewTypes { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Per-entity configuration lives in Infrastructure/Data/Configurations.
            modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
        }
    }
}
