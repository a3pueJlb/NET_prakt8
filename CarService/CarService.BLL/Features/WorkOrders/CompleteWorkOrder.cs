using CarService.BLL.Common;
using CarService.DAL.Data;
using CarService.DAL.Entities;
using MediatR;

namespace CarService.BLL.Features.WorkOrders;

public record CompleteWorkOrderCommand(int Id) : IRequest;

public class CompleteWorkOrderHandler : IRequestHandler<CompleteWorkOrderCommand>
{
    private readonly AppDbContext _db;
    private readonly ICurrentUser _user;

    public CompleteWorkOrderHandler(AppDbContext db, ICurrentUser user)
    {
        _db = db;
        _user = user;
    }

    public async Task Handle(CompleteWorkOrderCommand request, CancellationToken ct)
    {
        var workOrder = await WorkOrderAccess.FindWorkOrderAsync(_db, _user, request.Id, ct);
        WorkOrderAccess.EnsureCanChangeStatus(
            workOrder, [WorkOrderStatus.InProgress], WorkOrderStatus.Done);

        workOrder.Status = WorkOrderStatus.Done;
        await _db.SaveChangesAsync(ct);
    }
}