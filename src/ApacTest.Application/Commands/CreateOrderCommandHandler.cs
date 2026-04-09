using ApacTest.Application.DTOs;
using ApacTest.Application.Interfaces;
using ApacTest.Domain.Entities;
using ApacTest.Domain.Exceptions;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ApacTest.Application.Commands;

public class CreateOrderCommandHandler : IRequestHandler<CreateOrderCommand, OrderResponse>
{
    private readonly IAppDbContext _db;
    private readonly IDateTimeProvider _dateTime;
    private readonly ILogger<CreateOrderCommandHandler> _logger;

    public CreateOrderCommandHandler(
        IAppDbContext db,
        IDateTimeProvider dateTime,
        ILogger<CreateOrderCommandHandler> logger)
    {
        _db = db;
        _dateTime = dateTime;
        _logger = logger;
    }

    public async Task<OrderResponse> Handle(CreateOrderCommand request, CancellationToken cancellationToken)
    {
        _logger.LogInformation(
            "Creating order for ParentId={ParentId}, StudentId={StudentId}, CanteenId={CanteenId}, FulfilmentDate={FulfilmentDate}, ItemCount={ItemCount}",
            request.ParentId, request.StudentId, request.CanteenId, request.FulfilmentDate, request.Items.Count);

        if (!string.IsNullOrWhiteSpace(request.IdempotencyKey))
        {
            var existing = await _db.IdempotencyRecords
                .FirstOrDefaultAsync(r => r.Key == request.IdempotencyKey, cancellationToken);

            if (existing != null && !existing.IsExpired())
            {
                _logger.LogInformation("Idempotent request detected for key={IdempotencyKey}, returning existing OrderId={OrderId}",
                    request.IdempotencyKey, existing.OrderId);
                return await GetOrderResponse(existing.OrderId, cancellationToken);
            }
        }

        var parent = await _db.Parents.FindAsync(new object[] { request.ParentId }, cancellationToken)
            ?? throw new DomainException($"Parent '{request.ParentId}' not found.");

        var student = await _db.Students
            .FirstOrDefaultAsync(s => s.Id == request.StudentId && s.ParentId == request.ParentId, cancellationToken)
            ?? throw new DomainException($"Student '{request.StudentId}' not found or does not belong to parent.");

        var canteen = await _db.Canteens.FindAsync(new object[] { request.CanteenId }, cancellationToken)
            ?? throw new DomainException($"Canteen '{request.CanteenId}' not found.");

        var now = _dateTime.UtcNow;
        if (canteen.IsPastCutOff(now, request.FulfilmentDate))
        {
            _logger.LogWarning("Order rejected: past cut-off time {CutOff} for canteen {CanteenId}",
                canteen.CutOffTime, canteen.Id);
            throw new DomainException(
                $"Order rejected: past canteen cut-off time of {canteen.CutOffTime} for fulfilment date {request.FulfilmentDate}.");
        }

        if (!canteen.IsOpenOn(request.FulfilmentDate.DayOfWeek))
        {
            throw new DomainException(
                $"Canteen is not open on {request.FulfilmentDate.DayOfWeek}.");
        }

        var menuItemIds = request.Items.Select(i => i.MenuItemId).ToList();
        var menuItems = await _db.MenuItems
            .Where(mi => menuItemIds.Contains(mi.Id) && mi.CanteenId == request.CanteenId)
            .ToListAsync(cancellationToken);

        if (menuItems.Count != menuItemIds.Distinct().Count())
            throw new DomainException("One or more menu items not found in the specified canteen.");

        foreach (var menuItem in menuItems)
        {
            if (student.HasAllergenConflict(menuItem.AllergenTags))
            {
                _logger.LogWarning("Order rejected: allergen conflict for student {StudentId} with menu item {MenuItemId} ({MenuItemName})",
                    student.Id, menuItem.Id, menuItem.Name);
                throw new DomainException(
                    $"Order rejected: menu item '{menuItem.Name}' contains allergens that conflict with student's recorded allergens.");
            }
        }

        var dailyStocks = await _db.DailyStocks
            .Where(ds => menuItemIds.Contains(ds.MenuItemId) && ds.Date == request.FulfilmentDate)
            .ToListAsync(cancellationToken);

        foreach (var item in request.Items)
        {
            var menuItem = menuItems.First(mi => mi.Id == item.MenuItemId);
            if (menuItem.DailyStockCount is null) continue;

            var dailyStock = dailyStocks.FirstOrDefault(ds => ds.MenuItemId == item.MenuItemId);
            if (dailyStock == null)
            {
                dailyStock = new DailyStock(item.MenuItemId, request.FulfilmentDate);
                _db.DailyStocks.Add(dailyStock);
                dailyStocks.Add(dailyStock);
            }

            if (!menuItem.HasSufficientStock(item.Quantity, dailyStock.QuantitySold))
            {
                _logger.LogWarning("Order rejected: insufficient stock for menu item {MenuItemId} ({MenuItemName}). Requested={Requested}, Sold={Sold}, DailyLimit={DailyLimit}",
                    menuItem.Id, menuItem.Name, item.Quantity, dailyStock.QuantitySold, menuItem.DailyStockCount);
                throw new DomainException(
                    $"Insufficient stock for menu item '{menuItem.Name}'. Available: {menuItem.DailyStockCount - dailyStock.QuantitySold}, Requested: {item.Quantity}.");
            }
        }

        decimal total = 0;
        foreach (var item in request.Items)
        {
            var menuItem = menuItems.First(mi => mi.Id == item.MenuItemId);
            total += menuItem.Price * item.Quantity;
        }

        if (!parent.HasSufficientBalance(total))
        {
            _logger.LogWarning("Order rejected: insufficient wallet balance for parent {ParentId}. Required={Total}, Balance={Balance}",
                parent.Id, total, parent.WalletBalance);
            throw new DomainException(
                $"Insufficient wallet balance. Required: ${total:F2}, Available: ${parent.WalletBalance:F2}.");
        }

        var order = new Order(Guid.NewGuid(), parent.Id, student.Id, canteen.Id,
            request.FulfilmentDate, request.IdempotencyKey);

        foreach (var item in request.Items)
        {
            var menuItem = menuItems.First(mi => mi.Id == item.MenuItemId);
            order.AddItem(menuItem.Id, menuItem.Name, menuItem.Price, item.Quantity);

            var dailyStock = dailyStocks.FirstOrDefault(ds => ds.MenuItemId == item.MenuItemId);
            dailyStock?.IncrementSold(item.Quantity);
        }

        parent.DebitWallet(total);
        _db.Orders.Add(order);

        if (!string.IsNullOrWhiteSpace(request.IdempotencyKey))
        {
            _db.IdempotencyRecords.Add(new IdempotencyRecord(request.IdempotencyKey, order.Id));
        }

        await _db.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Order created successfully. OrderId={OrderId}, Total={Total}, NewWalletBalance={WalletBalance}",
            order.Id, total, parent.WalletBalance);

        return MapToResponse(order);
    }

    private async Task<OrderResponse> GetOrderResponse(Guid orderId, CancellationToken cancellationToken)
    {
        var order = await _db.Orders
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == orderId, cancellationToken)
            ?? throw new DomainException($"Order '{orderId}' not found.");
        return MapToResponse(order);
    }

    private static OrderResponse MapToResponse(Order order)
    {
        return new OrderResponse(
            order.Id,
            order.ParentId,
            order.StudentId,
            order.CanteenId,
            order.FulfilmentDate,
            order.Status,
            order.TotalAmount,
            order.CreatedAtUtc,
            order.Items.Select(i => new DTOs.OrderItemResponse(
                i.Id, i.MenuItemId, i.MenuItemName, i.UnitPrice, i.Quantity,
                i.UnitPrice * i.Quantity)).ToList());
    }
}