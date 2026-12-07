using CarService.BLL.Common;
using CarService.BLL.Dtos;
using CarService.DAL.Data;
using MediatR;

namespace CarService.BLL.Features.WorkOrders;

public record UpdateWorkOrderLineCommand(int WorkOrderId, int LineId, UpdateWorkOrderLineDto Dto)
    : IRequest;

public class UpdateWorkOrderLineHandler : IRequestHandler<UpdateWorkOrderLineCommand>
{
    private readonly AppDbContext _db;
    private readonly ICurrentUser _user;

    public UpdateWorkOrderLineHandler(AppDbContext db, ICurrentUser user)
    {
        _db = db;
        _user = user;
    }

    public async Task Handle(UpdateWorkOrderLineCommand request, CancellationToken ct)
    {
        var workOrder = await WorkOrderAccess.FindWorkOrderAsync(_db, _user, request.WorkOrderId, ct);
        WorkOrderAccess.EnsureLinesEditable(workOrder);

        var line = await WorkOrderAccess.FindLineAsync(_db, workOrder.Id, request.LineId, ct);
        line.Comment = string.IsNullOrWhiteSpace(request.Dto.Comment)
            ? null
            : request.Dto.Comment.Trim();

        await _db.SaveChangesAsync(ct);
    }
}