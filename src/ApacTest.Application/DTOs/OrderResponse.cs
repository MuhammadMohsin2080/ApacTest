using ApacTest.Domain.Enums;

namespace ApacTest.Application.DTOs;

public record OrderResponse(
    Guid Id,
    Guid ParentId,
    Guid StudentId,
    Guid CanteenId,
    DateOnly FulfilmentDate,
    OrderStatus Status,
    decimal TotalAmount,
    DateTime CreatedAtUtc,
    List<OrderItemResponse> Items);

public record OrderItemResponse(
    Guid Id,
    Guid MenuItemId,
    string MenuItemName,
    decimal UnitPrice,
    int Quantity,
    decimal LineTotal);