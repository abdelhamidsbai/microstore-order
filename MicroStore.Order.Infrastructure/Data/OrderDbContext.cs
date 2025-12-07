using Microsoft.EntityFrameworkCore;
using MicroStore.Order.Domain.Entities;

namespace MicroStore.Order.Infrastructure.Data
{
    public class OrderDbContext : DbContext
    {
        public OrderDbContext(DbContextOptions<OrderDbContext> options) : base(options)
        {
        }

        public DbSet<Domain.Entities.Order> Orders { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Configuration de l'entité Order
            modelBuilder.Entity<Domain.Entities.Order>(entity =>
            {
                entity.HasKey(o => o.Id);

                entity.Property(o => o.Id)
                    .ValueGeneratedOnAdd();

                entity.Property(o => o.OrderDate)
                    .IsRequired();

                entity.Property(o => o.ProductId)
                    .IsRequired();

                entity.Property(o => o.Quantity)
                    .IsRequired();

                entity.Property(o => o.TotalAmount)
                    .IsRequired()
                    .HasPrecision(10, 2);
            });
        }
    }
}
