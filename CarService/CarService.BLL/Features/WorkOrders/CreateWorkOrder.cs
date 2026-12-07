using System.ComponentModel.DataAnnotations;
using CarService.BLL.Common;
using CarService.BLL.Dtos;
using CarService.DAL.Data;
using CarService.DAL.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CarService.BLL.Features.WorkOrders;

public record CreateWorkOrderCommand(CreateWorkOrderDto Dto) : IRequest<WorkOrderDetailsDto>;

public class CreateWorkOrderHandler
    : IRequestHandler<CreateWorkOrderCommand, WorkOrderDetailsDto>
{
    private readonly AppDbContext _db;
    private readonly ICurrentUser _user;
    private readonly TimeProvider _time;

    public CreateWorkOrderHandler(AppDbContext db, ICurrentUser user, TimeProvider time)
    {
        _db = db;
        _user = user;
        _time = time;
    }

    public async Task<WorkOrderDetailsDto> Handle(
        CreateWorkOrderCommand request, CancellationToken ct)
    {
        var dto = request.Dto;

        var clientId = await WorkOrderAccess.GetOwnClientIdAsync(_db, _user, ct)
            ?? dto.ClientId
            ?? throw new ValidationException("Вкажіть клієнта (clientId)");

        if (!await _db.Clients.AnyAsync(c => c.Id == clientId, ct))
        {
            throw new NotFoundException("Клієнт", clientId);
        }

        string normalizedPlate = dto.PlateNumber.Trim().ToUpperInvariant();

        // Правило: на один держномер лише одне активне замовлення (New або InProgress) -> 409
        bool hasActiveOrder = await _db.WorkOrders.AnyAsync(
            w => w.PlateNumber.ToUpper() == normalizedPlate
                 && (w.Status == WorkOrderStatus.New || w.Status == WorkOrderStatus.InProgress),
            ct);

        if (hasActiveOrder)
        {
            throw new ConflictException(
                $"Для автомобіля з держномером {normalizedPlate} уже існує активне замовлення (New або InProgress)");
        }

        var workOrder = new WorkOrder
        {
            ClientId = clientId,
            CarModel = dto.CarModel.Trim(),
            PlateNumber = normalizedPlate,
            CreatedAt = _time.GetUtcNow().UtcDateTime,
            Status = WorkOrderStatus.New,
        };

        _db.WorkOrders.Add(workOrder);
        await _db.SaveChangesAsync(ct);

        return (await WorkOrderAccess.LoadDetailsAsync(_db, workOrder.Id, ct))!;
    }
}