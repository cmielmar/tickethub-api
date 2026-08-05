using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TicketHub.Api.Models;
using TicketHub.Domain.Services;

namespace TicketHub.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/events")]
public class EventsController(IEventService eventService) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(typeof(EventResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<EventResponse>> CreateEvent(CreateEventRequest request, CancellationToken ct)
    {
        var evt = await eventService.CreateEventAsync(
            request.Name, request.Venue, request.Category, request.StartsAt,
            request.TicketPrice, request.TicketCapacity, request.RefundPolicy, ct);

        var response = EventResponse.FromEntity(evt);
        return CreatedAtAction(nameof(GetEvent), new { eventId = evt.Id }, response);
    }

    [HttpGet]
    [ProducesResponseType(typeof(PagedResponse<EventResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponse<EventResponse>>> GetEvents(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20, [FromQuery] string? category = null,
        CancellationToken ct = default)
    {
        if (page < 1 || pageSize is < 1 or > 100)
        {
            return ValidationProblem("Page must be at least 1 and pageSize must be between 1 and 100.");
        }

        var result = await eventService.GetEventsAsync(page, pageSize, category, ct);
        return Ok(new PagedResponse<EventResponse>(
            result.Items.Select(EventResponse.FromEntity).ToList(),
            result.Page, result.PageSize, result.TotalCount, result.TotalPages));
    }

    [HttpGet("{eventId:guid}")]
    [ProducesResponseType(typeof(EventResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<EventResponse>> GetEvent(Guid eventId, CancellationToken ct)
    {
        var evt = await eventService.GetEventAsync(eventId, ct);
        return Ok(EventResponse.FromEntity(evt));
    }
}
