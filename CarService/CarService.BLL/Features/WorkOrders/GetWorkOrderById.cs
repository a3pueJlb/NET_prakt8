using CarService.BLL.Common;
using CarService.BLL.Dtos;
using CarService.DAL.Data;
using MediatR;

namespace CarService.BLL.Features.WorkOrders;

public record GetWorkOrderByIdQuery(int Id) : IRequest<WorkOrderDetailsDto>;

public class GetWorkOrderByIdHandler : IRequestHandler<GetWorkOrderByIdQuery, WorkOrderDetailsDto>
{
    private readonly AppDbContext _db;
    private readonly ICurrentUser _user;

    public GetWorkOrderByIdHandler(AppDbContext db, ICurrentUser user)
    {
        _db = db;
        _user = user;
    }

    public async Task<WorkOrderDetailsDto> Handle(
        GetWorkOrderByIdQuery request, CancellationToken ct)
    {
        var details = await WorkOrderAccess.LoadDetailsAsync(_db, request.Id, ct)
            ?? throw new NotFoundException("Замовлення на ремонт", request.Id);

        await WorkOrderAccess.EnsureOwnerAsync(_db, _user, details.ClientId, ct);
        return details;
    }
}