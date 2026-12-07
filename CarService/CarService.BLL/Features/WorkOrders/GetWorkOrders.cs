using CarService.BLL.Common;
using CarService.BLL.Dtos;
using CarService.DAL.Data;
using MediatR;

namespace CarService.BLL.Features.WorkOrders;

public record GetWorkOrdersQuery(WorkOrderQuery Query, bool OnlyMine = false)
    : IRequest<PagedResult<WorkOrderListItemDto>>;

public class GetWorkOrdersHandler
    : IRequestHandler<GetWorkOrdersQuery, PagedResult<WorkOrderListItemDto>>
{
    private readonly AppDbContext _db;
    private readonly ICurrentUser _user;

    public GetWorkOrdersHandler(AppDbContext db, ICurrentUser user)
    {
        _db = db;
        _user = user;
    }

    public async Task<PagedResult<WorkOrderListItemDto>> Handle(
        GetWorkOrdersQuery request, CancellationToken ct)
    {
        var query = request.Query;

        if (request.OnlyMine)
        {
            var myClientId = await WorkOrderAccess.FindCurrentClientIdAsync(_db, _user, ct);
            return myClientId is null
                ? new PagedResult<WorkOrderListItemDto>([], query.Page, query.PageSize, 0)
                : await WorkOrderAccess.QueryWorkOrdersAsync(_db, query, myClientId, ct);
        }

        var ownClientId = await WorkOrderAccess.GetOwnClientIdAsync(_db, _user, ct);
        return await WorkOrderAccess.QueryWorkOrdersAsync(
            _db, query, ownClientId ?? query.ClientId, ct);
    }
}