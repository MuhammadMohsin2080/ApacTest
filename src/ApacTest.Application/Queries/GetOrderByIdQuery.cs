using ApacTest.Application.DTOs;
using MediatR;

namespace ApacTest.Application.Queries;

public record GetOrderByIdQuery(Guid OrderId) : IRequest<OrderResponse?>;