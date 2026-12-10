using OrderService.Application.DTOs;
using OrderService.Application.Interfaces;
using System.Net;
using System.Net.Http.Json;

namespace OrderService.Infrastructure.ExternalServices;
public class ProductServiceClient : IProductServiceClient
{
    private readonly HttpClient _httpClient;

    public ProductServiceClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<ProductInfoResponse?> GetProductByIdAsync(Guid productId)
    {
        var response = await _httpClient.GetAsync(
            $"/api/Products/{productId}");

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();

        return await response.Content
            .ReadFromJsonAsync<ProductInfoResponse>();
    }
}
