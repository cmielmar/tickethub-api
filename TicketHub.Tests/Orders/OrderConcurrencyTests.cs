using System.Net;
using System.Net.Http.Json;
using TicketHub.Api.Models;
using TicketHub.Tests.Infrastructure;
using Xunit;

namespace TicketHub.Tests.Orders;

/// <summary>
/// Fires many simultaneous orders at the last few tickets of an event.
///
/// Written and watched failing *before* any concurrency control existed: a test for a race that
/// has never been seen to go red is not evidence that the race is handled, only that this run
/// didn't interleave badly enough to catch it.
/// </summary>
public class OrderConcurrencyTests(CustomWebApplicationFactory factory)
    : IClassFixture<CustomWebApplicationFactory>
{
    private const int Capacity = 2;
    private const int SimultaneousBuyers = 25;

    private readonly HttpClient client = factory.CreateAuthenticatedClient();

    [Fact]
    public async Task PlaceOrder_NeverSellsMoreTicketsThanTheEventHas()
    {
        var evt = await CreateEventAsync(Capacity);

        // Build every request first and release them on one signal, so their reads of
        // TicketsSold overlap instead of politely queueing behind each other.
        var gate = new TaskCompletionSource();

        var attempts = Enumerable.Range(0, SimultaneousBuyers)
            .Select(async buyer =>
            {
                await gate.Task;
                return await client.PostAsJsonAsync("/api/orders", new PlaceOrderRequest(
                    $"buyer{buyer}@example.com", [new OrderLineRequest(evt.Id, 1)]));
            })
            .ToList();

        gate.SetResult();
        var responses = await Task.WhenAll(attempts);

        var accepted = responses.Count(r => r.StatusCode == HttpStatusCode.Created);
        var rejected = responses.Count(r => r.StatusCode == HttpStatusCode.Conflict);
        var refreshed = await client.GetFromJsonAsync<EventResponse>($"/api/events/{evt.Id}");

        var outcome =
            $"capacity {Capacity}, {accepted} accepted, {rejected} rejected as sold out, " +
            $"TicketsSold left at {refreshed!.TicketsSold}";

        // The business invariant: an event with two tickets cannot sell three.
        Assert.True(accepted <= Capacity, $"Oversold — {outcome}.");

        // The counter must agree with what was actually sold. A lost update shows up here as a
        // TicketsSold lower than the number of orders that succeeded.
        Assert.True(accepted == refreshed.TicketsSold, $"Counter drifted — {outcome}.");

        // Nothing should fail for a reason other than being sold out.
        Assert.True(accepted + rejected == SimultaneousBuyers, $"Unexpected failure — {outcome}.");
    }

    private async Task<EventResponse> CreateEventAsync(int capacity)
    {
        var response = await client.PostAsJsonAsync("/api/events", new CreateEventRequest(
            "Sold Out Show", "Test Hall", "Music", DateTimeOffset.UtcNow.AddDays(10),
            TicketPrice: 20.00m, TicketCapacity: capacity));

        return (await response.Content.ReadFromJsonAsync<EventResponse>())!;
    }
}
