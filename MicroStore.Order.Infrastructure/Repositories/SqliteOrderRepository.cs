using MicroStore.Order.Domain.Repositories;
using Microsoft.EntityFrameworkCore;

namespace MicroStore.Order.Infrastructure.Repositories
{
    public class SqliteOrderRepository : IOrderRepository
    {
        private readonly Data.OrderDbContext _dbContext;

        public SqliteOrderRepository(Data.OrderDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task CreateAsync(Domain.Entities.Order order)
        {
            await _dbContext.Orders.AddAsync(order);
            await _dbContext.SaveChangesAsync();
        }

        public async Task<List<Domain.Entities.Order>> GetAllAsync()
        {
            return await _dbContext.Orders.ToListAsync();
        }
    }
}
