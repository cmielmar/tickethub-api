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

    private async Task<EventResponse> CreateEventAsync(
        int capacity = 10,
        decimal price = 20.00m,
        RefundPolicyKind refundPolicy = RefundPolicyKind.Full,
        int startsInDays = 10)
    {
        var response = await client.PostAsJsonAsync("/api/events", new CreateEventRequest(
            "Test Concert", "Test Hall", "Music", DateTimeOffset.UtcNow.AddDays(startsInDays),
            price, capacity, refundPolicy));
        return (await response.Content.ReadFromJsonAsync<EventResponse>())!;
    }

    private async Task<OrderResponse> PlaceOrderAsync(string email, params OrderLineRequest[] lines)
    {
        var response = await client.PostAsJsonAsync("/api/orders", new PlaceOrderRequest(email, lines));
        return (await response.Content.ReadFromJsonAsync<OrderResponse>())!;
    }

    [Fact]
    public async Task PlaceOrder_ReturnsCreated_AndComputesTotal()
    {
        var evt = await CreateEventAsync(capacity: 10, price: 25.00m);

        var response = await client.PostAsJsonAsync("/api/orders", new PlaceOrderRequest(
            "fan@example.com", [new OrderLineRequest(evt.Id, 3)]));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<OrderResponse>();

        Assert.Equal(75.00m, body!.TotalAmount);
        Assert.Equal(OrderStatus.Placed, body.Status);
    }

    [Fact]
    public async Task PlaceOrder_DecreasesEventTicketsRemaining()
    {
        var evt = await CreateEventAsync(capacity: 10);

        await client.PostAsJsonAsync("/api/orders", new PlaceOrderRequest(
            "fan2@example.com", [new OrderLineRequest(evt.Id, 4)]));

        var refreshed = await client.GetFromJsonAsync<EventResponse>($"/api/events/{evt.Id}");
        Assert.Equal(6, refreshed!.TicketsRemaining);
    }

    [Fact]
    public async Task PlaceOrder_ReturnsConflict_WhenNotEnoughTicketsRemain()
    {
        var evt = await CreateEventAsync(capacity: 2);

        var response = await client.PostAsJsonAsync("/api/orders", new PlaceOrderRequest(
            "fan3@example.com", [new OrderLineRequest(evt.Id, 5)]));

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
        var evt = await CreateEventAsync(capacity: 10);
        var placed = await client.PostAsJsonAsync("/api/orders", new PlaceOrderRequest(
            "fan6@example.com", [new OrderLineRequest(evt.Id, 3)]));
        var order = await placed.Content.ReadFromJsonAsync<OrderResponse>();

        var cancelResponse = await client.PostAsync($"/api/orders/{order!.Id}/cancel", content: null);
        Assert.Equal(HttpStatusCode.OK, cancelResponse.StatusCode);

        var refreshedEvent = await client.GetFromJsonAsync<EventResponse>($"/api/events/{evt.Id}");
        Assert.Equal(10, refreshedEvent!.TicketsRemaining);
    }

    [Fact]
    public async Task CancelOrder_ReturnsConflict_WhenAlreadyCancelled()
    {
        var evt = await CreateEventAsync(capacity: 10);
        var placed = await client.PostAsJsonAsync("/api/orders", new PlaceOrderRequest(
            "fan7@example.com", [new OrderLineRequest(evt.Id, 1)]));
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
    public async Task CancelOrder_RefundsInFull_UnderTheDefaultPolicy()
    {
        var evt = await CreateEventAsync(capacity: 10, price: 20.00m);
        var order = await PlaceOrderAsync("refund-full@example.com", new OrderLineRequest(evt.Id, 2));

        var response = await client.PostAsync($"/api/orders/{order.Id}/cancel", content: null);
        var cancelled = await response.Content.ReadFromJsonAsync<OrderResponse>();

        Assert.Equal(40.00m, cancelled!.RefundAmount);
    }

    [Fact]
    public async Task CancelOrder_RefundsHalf_WhenATieredEventIsInsideTheWeek()
    {
        var evt = await CreateEventAsync(
            capacity: 10, price: 20.00m, refundPolicy: RefundPolicyKind.Tiered, startsInDays: 3);
        var order = await PlaceOrderAsync("refund-tiered@example.com", new OrderLineRequest(evt.Id, 2));

        var response = await client.PostAsync($"/api/orders/{order.Id}/cancel", content: null);
        var cancelled = await response.Content.ReadFromJsonAsync<OrderResponse>();

        Assert.Equal(20.00m, cancelled!.RefundAmount);
    }

    [Fact]
    public async Task CancelOrder_ReturnsTicketsButNoMoney_ForANonRefundableEvent()
    {
        var evt = await CreateEventAsync(
            capacity: 10, price: 20.00m, refundPolicy: RefundPolicyKind.NonRefundable);
        var order = await PlaceOrderAsync("refund-none@example.com", new OrderLineRequest(evt.Id, 3));

        var response = await client.PostAsync($"/api/orders/{order.Id}/cancel", content: null);
        var cancelled = await response.Content.ReadFromJsonAsync<OrderResponse>();

        Assert.Equal(0m, cancelled!.RefundAmount);

        var refreshed = await client.GetFromJsonAsync<EventResponse>($"/api/events/{evt.Id}");
        Assert.Equal(10, refreshed!.TicketsRemaining);
    }

    [Fact]
    public async Task CancelOrder_RefundsPartially_WhenLinesSpanEventsWithDifferentPolicies()
    {
        var full = await CreateEventAsync(capacity: 10, price: 20.00m);
        var tiered = await CreateEventAsync(
            capacity: 10, price: 20.00m, refundPolicy: RefundPolicyKind.Tiered, startsInDays: 3);
        var none = await CreateEventAsync(
            capacity: 10, price: 20.00m, refundPolicy: RefundPolicyKind.NonRefundable);

        var order = await PlaceOrderAsync(
            "refund-mixed@example.com",
            new OrderLineRequest(full.Id, 1),
            new OrderLineRequest(tiered.Id, 1),
            new OrderLineRequest(none.Id, 1));

        Assert.Equal(60.00m, order.TotalAmount);

        var response = await client.PostAsync($"/api/orders/{order.Id}/cancel", content: null);
        var cancelled = await response.Content.ReadFromJsonAsync<OrderResponse>();

        // 20.00 full + 10.00 half + 0.00 non-refundable.
        Assert.Equal(30.00m, cancelled!.RefundAmount);
    }

    [Fact]
    public async Task PlaceOrder_LeavesRefundAmountUnset_UntilCancellation()
    {
        var evt = await CreateEventAsync(capacity: 10);
        var order = await PlaceOrderAsync("refund-unset@example.com", new OrderLineRequest(evt.Id, 1));

        Assert.Null(order.RefundAmount);
    }

    [Fact]
    public async Task CreateEvent_ReturnsBadRequest_ForAnUndefinedRefundPolicy()
    {
        var response = await client.PostAsJsonAsync("/api/events", new
        {
            Name = "Test Concert",
            Venue = "Test Hall",
            Category = "Music",
            StartsAt = DateTimeOffset.UtcNow.AddDays(10),
            TicketPrice = 20.00m,
            TicketCapacity = 10,
            RefundPolicy = 99,
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetOrdersForCustomer_ReturnsOnlyThatCustomersOrders()
    {
        var evt = await CreateEventAsync(capacity: 20);
        await client.PostAsJsonAsync("/api/orders", new PlaceOrderRequest(
            "isolated-customer@example.com", [new OrderLineRequest(evt.Id, 1)]));

        var response = await client.GetAsync("/api/customers/isolated-customer@example.com/orders");
        var body = await response.Content.ReadFromJsonAsync<PagedResponse<OrderResponse>>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.All(body!.Items, o => Assert.Equal("isolated-customer@example.com", o.CustomerEmail));
    }

    [Fact]
    public async Task GetOrdersForCustomer_ReturnsBadRequest_ForInvalidPagination()
    {
        var response = await client.GetAsync("/api/customers/fan@example.com/orders?page=1&pageSize=0");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
