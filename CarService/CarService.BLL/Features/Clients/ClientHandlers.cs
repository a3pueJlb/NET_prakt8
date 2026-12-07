using CarService.BLL.Common;
using CarService.BLL.Dtos;
using CarService.BLL.Features.WorkOrders;
using CarService.DAL.Data;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CarService.BLL.Features.Clients;

public record GetClientsQuery(PageQuery Query) : IRequest<PagedResult<ClientListItemDto>>;

public class GetClientsHandler : IRequestHandler<GetClientsQuery, PagedResult<ClientListItemDto>>
{
    private readonly AppDbContext _db;
    public GetClientsHandler(AppDbContext db) => _db = db;

    public async Task<PagedResult<ClientListItemDto>> Handle(
        GetClientsQuery request, CancellationToken ct) =>
        await _db.Clients
            .AsNoTracking()
            .OrderBy(c => c.FullName)
            .ThenBy(c => c.Id)
            .Select(c => new ClientListItemDto(
                c.Id,
                c.FullName,
                c.Phone,
                c.User != null ? c.User.Email : null,
                c.WorkOrders.Count))
            .ToPagedResultAsync(request.Query, ct);
}

public record GetClientWorkOrdersQuery(int ClientId, WorkOrderQuery Query)
    : IRequest<PagedResult<WorkOrderListItemDto>>;

public class GetClientWorkOrdersHandler
    : IRequestHandler<GetClientWorkOrdersQuery, PagedResult<WorkOrderListItemDto>>
{
    private readonly AppDbContext _db;
    public GetClientWorkOrdersHandler(AppDbContext db) => _db = db;

    public async Task<PagedResult<WorkOrderListItemDto>> Handle(
        GetClientWorkOrdersQuery request, CancellationToken ct)
    {
        if (!await _db.Clients.AnyAsync(c => c.Id == request.ClientId, ct))
        {
            throw new NotFoundException("Клієнт", request.ClientId);
        }

        return await WorkOrderAccess.QueryWorkOrdersAsync(_db, request.Query, request.ClientId, ct);
    }
}