namespace ApacTest.Application.DTOs;

public record OrderItemDto(Guid MenuItemId, int Quantity);

public record CreateOrderRequest(
    Guid ParentId,
    Guid StudentId,
    Guid CanteenId,
    DateOnly FulfilmentDate,
    List<OrderItemDto> Items);