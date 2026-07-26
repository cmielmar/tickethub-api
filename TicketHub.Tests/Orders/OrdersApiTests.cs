using System.Net;
using System.Net.Http.Json;
using TicketHub.Api.Models;
using TicketHub.Domain.Enums;
using TicketHub.Tests.Infrastructure;
using Xunit;

namespace TicketHub.Tests.Orders;

public class OrdersApiTests(CustomWebApplicationFactory factory) : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient client = factory.CreateAuthenticatedClient();

    private async Task<EventResponse> CreateEventAsync(int capacity = 10, decimal price = 20.00m)
    {
        var response = await client.PostAsJsonAsync("/api/events", new CreateEventRequest(
            "Test Concert", "Test Hall", "Music", DateTimeOffset.UtcNow.AddDays(10), price, capacity));
        return (await response.Content.ReadFromJsonAsync<EventResponse>())!;
    }

    [Fact]
    public async Task PlaceOrder_ReturnsCreated_AndComputesTotal()
    {
        var @event = await CreateEventAsync(capacity: 10, price: 25.00m);

        var response = await client.PostAsJsonAsync("/api/orders", new PlaceOrderRequest(
            "fan@example.com", [new OrderLineRequest(@event.Id, 3)]));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<OrderResponse>();

        Assert.Equal(75.00m, body!.TotalAmount);
        Assert.Equal(OrderStatus.Placed, body.Status);
    }

    [Fact]
    public async Task PlaceOrder_DecreasesEventTicketsRemaining()
    {
        var @event = await CreateEventAsync(capacity: 10);

        await client.PostAsJsonAsync("/api/orders", new PlaceOrderRequest(
            "fan2@example.com", [new OrderLineRequest(@event.Id, 4)]));

        var refreshed = await client.GetFromJsonAsync<EventResponse>($"/api/events/{@event.Id}");
        Assert.Equal(6, refreshed!.TicketsRemaining);
    }

    [Fact]
    public async Task PlaceOrder_ReturnsConflict_WhenNotEnoughTicketsRemain()
    {
        var @event = await CreateEventAsync(capacity: 2);

        var response = await client.PostAsJsonAsync("/api/orders", new PlaceOrderRequest(
            "fan3@example.com", [new OrderLineRequest(@event.Id, 5)]));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task PlaceOrder_ReturnsNotFound_ForUnknownEvent()
    {
        var response = await client.PostAsJsonAsync("/api/orders", new PlaceOrderRequest(
            "fan4@example.com", [new OrderLineRequest(Guid.NewGuid(), 1)]));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task PlaceOrder_ReturnsBadRequest_WhenNoLinesProvided()
    {
        var response = await client.PostAsJsonAsync("/api/orders", new PlaceOrderRequest("fan5@example.com", []));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task CancelOrder_ReturnsTicketsToEvent()
    {
        var @event = await CreateEventAsync(capacity: 10);
        var placed = await client.PostAsJsonAsync("/api/orders", new PlaceOrderRequest(
            "fan6@example.com", [new OrderLineRequest(@event.Id, 3)]));
        var order = await placed.Content.ReadFromJsonAsync<OrderResponse>();

        var cancelResponse = await client.PostAsync($"/api/orders/{order!.Id}/cancel", content: null);
        Assert.Equal(HttpStatusCode.OK, cancelResponse.StatusCode);

        var refreshedEvent = await client.GetFromJsonAsync<EventResponse>($"/api/events/{@event.Id}");
        Assert.Equal(10, refreshedEvent!.TicketsRemaining);
    }

    [Fact]
    public async Task CancelOrder_ReturnsConflict_WhenAlreadyCancelled()
    {
        var @event = await CreateEventAsync(capacity: 10);
        var placed = await client.PostAsJsonAsync("/api/orders", new PlaceOrderRequest(
            "fan7@example.com", [new OrderLineRequest(@event.Id, 1)]));
        var order = await placed.Content.ReadFromJsonAsync<OrderResponse>();

        await client.PostAsync($"/api/orders/{order!.Id}/cancel", content: null);
        var secondCancel = await client.PostAsync($"/api/orders/{order.Id}/cancel", content: null);

        Assert.Equal(HttpStatusCode.Conflict, secondCancel.StatusCode);
    }

    [Fact]
    public async Task CancelOrder_ReturnsNotFound_ForUnknownOrder()
    {
        var response = await client.PostAsync($"/api/orders/{Guid.NewGuid()}/cancel", content: null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetOrdersForCustomer_ReturnsOnlyThatCustomersOrders()
    {
        var @event = await CreateEventAsync(capacity: 20);
        await client.PostAsJsonAsync("/api/orders", new PlaceOrderRequest(
            "isolated-customer@example.com", [new OrderLineRequest(@event.Id, 1)]));

        var response = await client.GetAsync("/api/customers/isolated-customer@example.com/orders");
        var body = await response.Content.ReadFromJsonAsync<PagedResponse<OrderResponse>>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.All(body!.Items, o => Assert.Equal("isolated-customer@example.com", o.CustomerEmail));
    }
}
