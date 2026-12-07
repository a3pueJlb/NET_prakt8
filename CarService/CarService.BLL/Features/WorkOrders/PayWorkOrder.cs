using CarService.BLL.Common;
using CarService.DAL.Data;
using CarService.DAL.Entities;
using MediatR;

namespace CarService.BLL.Features.WorkOrders;

public record PayWorkOrderCommand(int Id) : IRequest;

public class PayWorkOrderHandler : IRequestHandler<PayWorkOrderCommand>
{
    private readonly AppDbContext _db;
    private readonly ICurrentUser _user;

    public PayWorkOrderHandler(AppDbContext db, ICurrentUser user)
    {
        _db = db;
        _user = user;
    }

    public async Task Handle(PayWorkOrderCommand request, CancellationToken ct)
    {
        var workOrder = await WorkOrderAccess.FindWorkOrderAsync(_db, _user, request.Id, ct);
        WorkOrderAccess.EnsureCanChangeStatus(
            workOrder, [WorkOrderStatus.Done], WorkOrderStatus.Paid);

        workOrder.Status = WorkOrderStatus.Paid;
        await _db.SaveChangesAsync(ct);
    }
}