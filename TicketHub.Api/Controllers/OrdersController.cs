using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TicketHub.Api.Models;
using TicketHub.Domain.Services;

namespace TicketHub.Api.Controllers;

[ApiController]
[Authorize]
[Route("api")]
public class OrdersController(IOrderService orderService) : ControllerBase
{
    [HttpPost("orders")]
    [ProducesResponseType(typeof(OrderResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<OrderResponse>> PlaceOrder(PlaceOrderRequest request, CancellationToken ct)
    {
        var lines = (request.Lines ?? [])
            .Select(line => new OrderLineItem(line.EventId, line.Quantity))
            .ToList();
        var order = await orderService.PlaceOrderAsync(request.CustomerEmail, lines, ct);

        var response = OrderResponse.FromEntity(order);
        return CreatedAtAction(nameof(GetOrder), new { orderId = order.Id }, response);
    }

    [HttpGet("orders/{orderId:guid}")]
    [ProducesResponseType(typeof(OrderResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<OrderResponse>> GetOrder(Guid orderId, CancellationToken ct)
    {
        var order = await orderService.GetOrderAsync(orderId, ct);
        return Ok(OrderResponse.FromEntity(order));
    }

    [HttpGet("customers/{customerEmail}/orders")]
    [ProducesResponseType(typeof(PagedResponse<OrderResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponse<OrderResponse>>> GetOrdersForCustomer(
        string customerEmail, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
    {
        if (page < 1 || pageSize is < 1 or > 100)
        {
            return ValidationProblem("Page must be at least 1 and pageSize must be between 1 and 100.");
        }

        var result = await orderService.GetOrdersForCustomerAsync(customerEmail, page, pageSize, ct);
        return Ok(new PagedResponse<OrderResponse>(
            result.Items.Select(OrderResponse.FromEntity).ToList(),
            result.Page, result.PageSize, result.TotalCount, result.TotalPages));
    }

    [HttpPost("orders/{orderId:guid}/cancel")]
    [ProducesResponseType(typeof(OrderResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<OrderResponse>> CancelOrder(Guid orderId, CancellationToken ct)
    {
        var order = await orderService.CancelOrderAsync(orderId, ct);
        return Ok(OrderResponse.FromEntity(order));
    }
}
