using System.Net;
using System.Net.Http.Json;
using TicketHub.Api.Models;
using TicketHub.Tests.Infrastructure;
using Xunit;

namespace TicketHub.Tests.Events;

public class EventsApiTests(CustomWebApplicationFactory factory) : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient client = factory.CreateAuthenticatedClient();

    private Task<HttpResponseMessage> CreateEventAsync(
        string name = "Synthwave Nights", string category = "Music", int capacity = 100) =>
        client.PostAsJsonAsync("/api/events", new CreateEventRequest(
            name, "Riverside Arena", category, DateTimeOffset.UtcNow.AddDays(30), 45.00m, capacity));

    [Fact]
    public async Task CreateEvent_ReturnsCreated_WithZeroTicketsSold()
    {
        var response = await CreateEventAsync();

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<EventResponse>();

        Assert.NotNull(body);
        Assert.Equal(0, body!.TicketsSold);
        Assert.Equal(100, body.TicketsRemaining);
    }

    [Fact]
    public async Task CreateEvent_ReturnsBadRequest_WhenCapacityIsZero()
    {
        var response = await client.PostAsJsonAsync("/api/events", new CreateEventRequest(
            "Broken Event", "Nowhere", "Test", DateTimeOffset.UtcNow.AddDays(1), 10m, 0));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetEvent_ReturnsNotFound_ForUnknownId()
    {
        var response = await client.GetAsync($"/api/events/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetEvent_ReturnsEvent_AfterCreation()
    {
        var created = await CreateEventAsync();
        var body = await created.Content.ReadFromJsonAsync<EventResponse>();

        var response = await client.GetAsync($"/api/events/{body!.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task GetEvents_ReturnsPagedResults_FilteredByCategory()
    {
        await CreateEventAsync("Jazz Night A", "Jazz");
        await CreateEventAsync("Jazz Night B", "Jazz");

        var response = await client.GetAsync("/api/events?page=1&pageSize=1&category=Jazz");
        var body = await response.Content.ReadFromJsonAsync<PagedResponse<EventResponse>>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Single(body!.Items);
        Assert.True(body.TotalCount >= 2);
    }

    [Fact]
    public async Task GetEvents_ReturnsBadRequest_ForInvalidPagination()
    {
        var response = await client.GetAsync("/api/events?page=0&pageSize=20");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
