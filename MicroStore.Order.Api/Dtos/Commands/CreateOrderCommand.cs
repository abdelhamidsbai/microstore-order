namespace MicroStore.Order.Api.Dtos.Commands
{
    public class CreateOrderCommand
    {
        public int ProductId { get; set; }
        public int Quantity { get; set; }
    }
}
