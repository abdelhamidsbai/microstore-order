using Microsoft.AspNetCore.Mvc;
using MicroStore.Order.Api.Clients;
using MicroStore.Order.Api.Dtos.Commands;
using MicroStore.Order.Api.Dtos.ViewModels;
using MicroStore.Order.Domain.Repositories;

namespace MicroStore.Order.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class OrdersController : ControllerBase
    {
        private readonly IOrderRepository _orderRepository;
        private readonly ProductServiceClient _productServiceClient;
        private readonly ILogger<OrdersController> _logger;

        public OrdersController(
            IOrderRepository orderRepository,
            ProductServiceClient productServiceClient,
            ILogger<OrdersController> logger)
        {
            _orderRepository = orderRepository;
            _productServiceClient = productServiceClient;
            _logger = logger;
        }

        [HttpPost]
        public async Task<ActionResult<OrderViewModel>> CreateOrder([FromBody] CreateOrderCommand command)
        {
            try
            {
                // 1. Récupérer le prix du produit via le service Product
                _logger.LogInformation($"Fetching price for product {command.ProductId}");
                var productPrice = await _productServiceClient.GetProductPriceAsync(command.ProductId);

                // 2. Calculer le montant total
                var totalAmount = productPrice * command.Quantity;

                // 3. Créer l'entité Order
                var order = new Domain.Entities.Order
                {
                    OrderDate = DateTime.UtcNow,
                    ProductId = command.ProductId,
                    Quantity = command.Quantity,
                    TotalAmount = totalAmount
                };

                // 4. Sauvegarder via le Repository
                await _orderRepository.CreateAsync(order);

                // 5. Retourner le ViewModel
                var viewModel = new OrderViewModel
                {
                    Id = order.Id,
                    Date = order.OrderDate,
                    Total = order.TotalAmount
                };

                _logger.LogInformation($"Order created successfully with ID {order.Id}");
                return CreatedAtAction(nameof(CreateOrder), new { id = order.Id }, viewModel);
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogError($"Error creating order: {ex.Message}");
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError($"Unexpected error creating order: {ex.Message}");
                return StatusCode(StatusCodes.Status500InternalServerError,
                    new { message = "An unexpected error occurred" });
            }
        }

        [HttpGet]
        public async Task<ActionResult<List<OrderViewModel>>> GetAllOrders()
        {
            try
            {
                var orders = await _orderRepository.GetAllAsync();
                var viewModels = orders.Select(o => new OrderViewModel
                {
                    Id = o.Id,
                    Date = o.OrderDate,
                    Total = o.TotalAmount
                }).ToList();

                return Ok(viewModels);
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error retrieving orders: {ex.Message}");
                return StatusCode(StatusCodes.Status500InternalServerError,
                    new { message = "An unexpected error occurred" });
            }
        }
    }
}
