using System.Net;
using System.Net.Http.Json;
using ApiFullTemplate.Application.Orders.Commands.CreateOrder;
using ApiFullTemplate.Application.Orders.Queries.GetOrderById;
using ApiFullTemplate.Integration.Tests.Infrastructure;
using FluentAssertions;
using Xunit;

namespace ApiFullTemplate.Integration.Tests.Orders;

public sealed class OrdersEndpointTests : IClassFixture<IntegrationTestWebAppFactory>
{
    private readonly HttpClient _client;

    public OrdersEndpointTests(IntegrationTestWebAppFactory factory)
        => _client = factory.CreateClient();

    [Fact]
    public async Task POST_Orders_ValidPayload_Returns201WithLocation()
    {
        // Arrange
        var command = new CreateOrderCommand(
            CustomerName: "Integration User",
            CustomerEmail: "integration@example.com",
            Items: [new OrderItemRequest("Test Product", 1, 99.99m)]);

        // Act
        var response = await _client.PostAsJsonAsync("/api/v1/orders", command);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        response.Headers.Location.Should().NotBeNull();

        var body = await response.Content.ReadFromJsonAsync<CreateOrderResponse>();
        body!.OrderId.Should().NotBeEmpty();
        body.TotalAmount.Should().Be(99.99m);
    }

    [Fact]
    public async Task GET_Orders_ById_ExistingOrder_Returns200()
    {
        // Arrange — first create an order
        var command = new CreateOrderCommand(
            CustomerName: "Get Test",
            CustomerEmail: "get@example.com",
            Items: [new OrderItemRequest("Widget", 3, 5.00m)]);

        var createResp = await _client.PostAsJsonAsync("/api/v1/orders", command);
        var created = await createResp.Content.ReadFromJsonAsync<CreateOrderResponse>();

        // Act
        var response = await _client.GetAsync($"/api/v1/orders/{created!.OrderId}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<OrderDetailDto>();
        body!.CustomerName.Should().Be("Get Test");
        body.TotalAmount.Should().Be(15.00m);
    }

    [Fact]
    public async Task GET_Orders_ById_NonExistentId_Returns404()
    {
        var response = await _client.GetAsync($"/api/v1/orders/{Guid.NewGuid()}");
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task POST_Orders_InvalidPayload_Returns400WithProblemDetails()
    {
        var command = new CreateOrderCommand(
            CustomerName: "",   // Invalid
            CustomerEmail: "not-an-email",
            Items: []);

        var response = await _client.PostAsJsonAsync("/api/v1/orders", command);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }
}
