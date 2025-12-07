using System.Text.Json;

namespace MicroStore.Order.Api.Clients
{
    public class ProductServiceClient
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<ProductServiceClient> _logger;

        public ProductServiceClient(HttpClient httpClient, ILogger<ProductServiceClient> logger)
        {
            _httpClient = httpClient;
            _logger = logger;
        }

        public async Task<double> GetProductPriceAsync(int productId)
        {
            try
            {
                var response = await _httpClient.GetAsync($"/api/products/{productId}");
                response.EnsureSuccessStatusCode();

                var content = await response.Content.ReadAsStringAsync();

                using (JsonDocument doc = JsonDocument.Parse(content))
                {
                    var root = doc.RootElement;
                    if (root.TryGetProperty("price", out JsonElement priceElement))
                    {
                        if (priceElement.TryGetDouble(out double price))
                        {
                            return price;
                        }
                    }
                }

                _logger.LogWarning($"Could not extract price from product {productId}");
                throw new InvalidOperationException($"Could not extract price from product response");
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError($"Error calling product service for product {productId}: {ex.Message}");
                throw new InvalidOperationException($"Failed to fetch product price for product {productId}", ex);
            }
        }
    }
}
