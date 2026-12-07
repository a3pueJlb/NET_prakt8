using CarService.BLL.Common;
using CarService.DAL.Data;
using MediatR;

namespace CarService.BLL.Features.WorkOrders;

public record RemoveWorkOrderLineCommand(int WorkOrderId, int LineId) : IRequest;

public class RemoveWorkOrderLineHandler : IRequestHandler<RemoveWorkOrderLineCommand>
{
    private readonly AppDbContext _db;
    private readonly ICurrentUser _user;

    public RemoveWorkOrderLineHandler(AppDbContext db, ICurrentUser user)
    {
        _db = db;
        _user = user;
    }

    public async Task Handle(RemoveWorkOrderLineCommand request, CancellationToken ct)
    {
        var workOrder = await WorkOrderAccess.FindWorkOrderAsync(_db, _user, request.WorkOrderId, ct);
        WorkOrderAccess.EnsureLinesEditable(workOrder);

        var line = await WorkOrderAccess.FindLineAsync(_db, workOrder.Id, request.LineId, ct);
        _db.WorkOrderLines.Remove(line);

        await _db.SaveChangesAsync(ct);
    }
}