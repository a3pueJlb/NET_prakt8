using CarService.BLL.Common;
using CarService.BLL.Dtos;
using CarService.DAL.Data;
using CarService.DAL.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CarService.BLL.Features.WorkOrders;

public record AddWorkOrderLineCommand(int WorkOrderId, AddWorkOrderLineDto Dto)
    : IRequest<WorkOrderLineDto>;

public class AddWorkOrderLineHandler
    : IRequestHandler<AddWorkOrderLineCommand, WorkOrderLineDto>
{
    private readonly AppDbContext _db;
    private readonly ICurrentUser _user;

    public AddWorkOrderLineHandler(AppDbContext db, ICurrentUser user)
    {
        _db = db;
        _user = user;
    }

    public async Task<WorkOrderLineDto> Handle(
        AddWorkOrderLineCommand request, CancellationToken ct)
    {
        var dto = request.Dto;

        var workOrder = await WorkOrderAccess.FindWorkOrderAsync(_db, _user, request.WorkOrderId, ct);
        WorkOrderAccess.EnsureLinesEditable(workOrder);

        var service = await _db.Services.FindAsync([dto.ServiceId], ct)
            ?? throw new NotFoundException("Послуга", dto.ServiceId);

        // Правило: одна послуга не додається в замовлення двічі -> 409
        if (await _db.WorkOrderLines.AnyAsync(
                l => l.WorkOrderId == request.WorkOrderId && l.ServiceId == dto.ServiceId, ct))
        {
            throw new ConflictException(
                $"Послугу «{service.Name}» ({service.Code}) уже додано до замовлення №{request.WorkOrderId}");
        }

        var line = new WorkOrderLine
        {
            WorkOrderId = workOrder.Id,
            ServiceId = service.Id,
            Price = service.Price,
            Comment = string.IsNullOrWhiteSpace(dto.Comment) ? null : dto.Comment.Trim(),
        };

        _db.WorkOrderLines.Add(line);
        await _db.SaveChangesAsync(ct);

        return new WorkOrderLineDto(
            line.Id, service.Id, service.Code, service.Name, line.Price, line.Comment);
    }
}