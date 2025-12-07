using MicroStore.Order.Domain.Repositories;

namespace MicroStore.Order.Infrastructure.Data
{
    public class OrderDatabaseSeeder : IOrderDatabaseSeeder
    {
        private readonly OrderDbContext _context;

        public OrderDatabaseSeeder(OrderDbContext context)
        {
            _context = context;
        }

        public void Seed()
        {
            // Vérifier si la base contient déjà des données
            if (_context.Orders.Any())
            {
                return;
            }

            var orders = new List<Domain.Entities.Order>
            {
                new Domain.Entities.Order
                {
                    OrderDate = DateTime.UtcNow.AddDays(-5),
                    ProductId = 1,
                    Quantity = 2,
                    TotalAmount = 49.98
                },
                new Domain.Entities.Order
                {
                    OrderDate = DateTime.UtcNow.AddDays(-3),
                    ProductId = 2,
                    Quantity = 1,
                    TotalAmount = 89.99
                },
                new Domain.Entities.Order
                {
                    OrderDate = DateTime.UtcNow.AddDays(-1),
                    ProductId = 3,
                    Quantity = 5,
                    TotalAmount = 149.95
                },
                new Domain.Entities.Order
                {
                    OrderDate = DateTime.UtcNow,
                    ProductId = 1,
                    Quantity = 3,
                    TotalAmount = 74.97
                }
            };

            _context.Orders.AddRange(orders);
            _context.SaveChanges();
        }
    }
}
