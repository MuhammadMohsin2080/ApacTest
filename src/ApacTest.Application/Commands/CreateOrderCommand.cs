using ApacTest.Application.DTOs;
using MediatR;

namespace ApacTest.Application.Commands;

public record CreateOrderCommand(
    Guid ParentId,
    Guid StudentId,
    Guid CanteenId,
    DateOnly FulfilmentDate,
    List<OrderItemDto> Items,
    string? IdempotencyKey) : IRequest<OrderResponse>;