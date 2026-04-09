using ApacTest.Application.DTOs;
using ApacTest.Application.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace ApacTest.Application.Queries;

public class GetOrderByIdQueryHandler : IRequestHandler<GetOrderByIdQuery, OrderResponse?>
{
    private readonly IAppDbContext _db;

    public GetOrderByIdQueryHandler(IAppDbContext db)
    {
        _db = db;
    }

    public async Task<OrderResponse?> Handle(GetOrderByIdQuery request, CancellationToken cancellationToken)
    {
        var order = await _db.Orders
            .AsNoTracking()
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == request.OrderId, cancellationToken);

        if (order is null) return null;

        return new OrderResponse(
            order.Id,
            order.ParentId,
            order.StudentId,
            order.CanteenId,
            order.FulfilmentDate,
            order.Status,
            order.TotalAmount,
            order.CreatedAtUtc,
            order.Items.Select(i => new OrderItemResponse(
                i.Id, i.MenuItemId, i.MenuItemName, i.UnitPrice, i.Quantity,
                i.UnitPrice * i.Quantity)).ToList());
    }
}