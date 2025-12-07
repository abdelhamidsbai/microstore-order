namespace MicroStore.Order.Domain.Repositories
{
    public interface IOrderRepository
    {
        Task CreateAsync(Entities.Order order);
        Task<List<Entities.Order>> GetAllAsync();
    }
}
