using CarService.BLL.Common;
using CarService.DAL.Data;
using CarService.DAL.Entities;
using MediatR;

namespace CarService.BLL.Features.WorkOrders;

public record CancelWorkOrderCommand(int Id) : IRequest;

public class CancelWorkOrderHandler : IRequestHandler<CancelWorkOrderCommand>
{
    private readonly AppDbContext _db;
    private readonly ICurrentUser _user;

    public CancelWorkOrderHandler(AppDbContext db, ICurrentUser user)
    {
        _db = db;
        _user = user;
    }

    public async Task Handle(CancelWorkOrderCommand request, CancellationToken ct)
    {
        var workOrder = await WorkOrderAccess.FindWorkOrderAsync(_db, _user, request.Id, ct);
        WorkOrderAccess.EnsureCanChangeStatus(
            workOrder,
            [WorkOrderStatus.New, WorkOrderStatus.InProgress],
            WorkOrderStatus.Cancelled);

        workOrder.Status = WorkOrderStatus.Cancelled;
        await _db.SaveChangesAsync(ct);
    }
}