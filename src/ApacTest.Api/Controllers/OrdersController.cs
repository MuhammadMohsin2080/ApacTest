using ApacTest.Application.Commands;
using ApacTest.Application.DTOs;
using ApacTest.Application.Queries;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ApacTest.Application.Interfaces;

namespace ApacTest.Api.Controllers;

[ApiController]
[Route("[controller]")]
public class OrdersController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ILogger<OrdersController> _logger;
    private readonly IAppDbContext _db;

    public OrdersController(IMediator mediator, ILogger<OrdersController> logger, IAppDbContext db)
    {
        _mediator = mediator;
        _logger = logger;
        _db = db;
    }

    [HttpPost]
    [ProducesResponseType(typeof(OrderResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> CreateOrder(
        [FromBody] CreateOrderRequest request,
        [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
        CancellationToken cancellationToken)
    {
        _logger.LogInformation("POST /orders received. ParentId={ParentId}, IdempotencyKey={IdempotencyKey}",
            request.ParentId, idempotencyKey);

        var command = new CreateOrderCommand(
            request.ParentId,
            request.StudentId,
            request.CanteenId,
            request.FulfilmentDate,
            request.Items,
            idempotencyKey);

        var result = await _mediator.Send(command, cancellationToken);
        return CreatedAtAction(nameof(GetOrder), new { id = result.Id }, result);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(OrderResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetOrder(Guid id, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new GetOrderByIdQuery(id), cancellationToken);
        if (result is null) return NotFound();
        return Ok(result);
    }

// [HttpGet]
//     public async Task<IActionResult> GetOrder( CancellationToken cancellationToken)
//     {
//         var result = await _db.Orders.ToListAsync(cancellationToken);
//         if (result is null) return NotFound();
//         return Ok(result);
//     }
}
