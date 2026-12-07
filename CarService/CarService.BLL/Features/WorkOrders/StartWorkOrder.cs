using CarService.BLL.Common;
using CarService.DAL.Data;
using CarService.DAL.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CarService.BLL.Features.WorkOrders;

public record StartWorkOrderCommand(int Id) : IRequest;

public class StartWorkOrderHandler : IRequestHandler<StartWorkOrderCommand>
{
    private readonly AppDbContext _db;
    private readonly ICurrentUser _user;

    public StartWorkOrderHandler(AppDbContext db, ICurrentUser user)
    {
        _db = db;
        _user = user;
    }

    public async Task Handle(StartWorkOrderCommand request, CancellationToken ct)
    {
        var workOrder = await WorkOrderAccess.FindWorkOrderAsync(_db, _user, request.Id, ct);
        WorkOrderAccess.EnsureCanChangeStatus(
            workOrder, [WorkOrderStatus.New], WorkOrderStatus.InProgress);

        // Правило: роботу не почати з порожнім замовленням -> 422
        var linesCount = await _db.WorkOrderLines
            .CountAsync(l => l.WorkOrderId == workOrder.Id, ct);

        if (linesCount == 0)
        {
            throw new BusinessRuleException(
                $"Неможливо розпочати роботу над порожнім замовленням №{workOrder.Id}: додайте хоча б одну послугу");
        }

        workOrder.Status = WorkOrderStatus.InProgress;
        await _db.SaveChangesAsync(ct);
    }
}