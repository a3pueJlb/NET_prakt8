using CarService.BLL.Common;
using CarService.BLL.Dtos;
using CarService.DAL.Data;
using CarService.DAL.Entities;
using Microsoft.EntityFrameworkCore;

namespace CarService.BLL.Features.WorkOrders;

internal static class WorkOrderAccess
{
    public static Task<int?> FindCurrentClientIdAsync(
        AppDbContext db, ICurrentUser user, CancellationToken ct) =>
        db.Clients
            .Where(c => c.UserId == user.UserId)
            .Select(c => (int?)c.Id)
            .FirstOrDefaultAsync(ct);

    public static async Task<int?> GetOwnClientIdAsync(
        AppDbContext db, ICurrentUser user, CancellationToken ct)
    {
        if (user.IsStaff())
        {
            return null;
        }

        return await FindCurrentClientIdAsync(db, user, ct)
            ?? throw new ForbiddenException("Обліковий запис не має профілю клієнта");
    }

    public static async Task EnsureOwnerAsync(
        AppDbContext db, ICurrentUser user, int clientId, CancellationToken ct)
    {
        var ownClientId = await GetOwnClientIdAsync(db, user, ct);
        if (ownClientId is not null && ownClientId != clientId)
        {
            throw new ForbiddenException("Замовлення на ремонт належить іншому клієнту");
        }
    }

    public static async Task<WorkOrder> FindWorkOrderAsync(
        AppDbContext db, ICurrentUser user, int id, CancellationToken ct)
    {
        var workOrder = await db.WorkOrders.FindAsync([id], ct)
            ?? throw new NotFoundException("Замовлення на ремонт", id);

        await EnsureOwnerAsync(db, user, workOrder.ClientId, ct);
        return workOrder;
    }

    public static async Task<WorkOrderLine> FindLineAsync(
        AppDbContext db, int workOrderId, int lineId, CancellationToken ct) =>
        await db.WorkOrderLines.FirstOrDefaultAsync(
                l => l.Id == lineId && l.WorkOrderId == workOrderId, ct)
            ?? throw new NotFoundException("Позиція замовлення", lineId);

    public static void EnsureLinesEditable(WorkOrder workOrder)
    {
        if (workOrder.Status is not (WorkOrderStatus.New or WorkOrderStatus.InProgress))
        {
            throw new ConflictException(
                $"Роботи можна змінювати лише у замовленнях зі статусами New або InProgress, поточний статус: {workOrder.Status}");
        }
    }

    public static void EnsureCanChangeStatus(
        WorkOrder workOrder, WorkOrderStatus[] allowedFrom, WorkOrderStatus to)
    {
        if (!allowedFrom.Contains(workOrder.Status))
        {
            throw new ConflictException($"Перехід {workOrder.Status} → {to} недопустимий");
        }
    }

    public static async Task<PagedResult<WorkOrderListItemDto>> QueryWorkOrdersAsync(
        AppDbContext db, WorkOrderQuery query, int? clientId, CancellationToken ct)
    {
        IQueryable<WorkOrder> orders = db.WorkOrders.AsNoTracking();

        if (clientId is not null)
        {
            orders = orders.Where(w => w.ClientId == clientId);
        }

        if (query.Status is not null)
        {
            orders = orders.Where(w => w.Status == query.Status);
        }

        if (!string.IsNullOrWhiteSpace(query.PlateNumber))
        {
            string normalizedPlate = query.PlateNumber.Trim().ToUpperInvariant();
            orders = orders.Where(w => w.PlateNumber.ToUpper() == normalizedPlate);
        }

        orders = query.Desc
            ? orders.OrderByDescending(w => w.CreatedAt).ThenByDescending(w => w.Id)
            : orders.OrderBy(w => w.CreatedAt).ThenBy(w => w.Id);

        return await orders
            .Select(w => new WorkOrderListItemDto(
                w.Id,
                w.Client.FullName,
                w.CarModel,
                w.PlateNumber,
                w.CreatedAt,
                w.Status,
                w.Lines.Count,
                w.Lines.Sum(l => l.Price)))
            .ToPagedResultAsync(query, ct);
    }

    public static async Task<WorkOrderDetailsDto?> LoadDetailsAsync(
        AppDbContext db, int id, CancellationToken ct)
    {
        var raw = await db.WorkOrders
            .AsNoTracking()
            .Where(w => w.Id == id)
            .Select(w => new
            {
                w.Id,
                w.ClientId,
                ClientName = w.Client.FullName,
                w.CarModel,
                w.PlateNumber,
                w.CreatedAt,
                w.Status,
                Services = w.Lines
                    .OrderBy(l => l.Id)
                    .Select(l => new WorkOrderLineDto(
                        l.Id,
                        l.ServiceId,
                        l.Service.Code,
                        l.Service.Name,
                        l.Price,
                        l.Comment))
                    .ToList()
            })
            .FirstOrDefaultAsync(ct);

        if (raw is null)
        {
            return null;
        }

        return new WorkOrderDetailsDto(
            raw.Id,
            raw.ClientId,
            raw.ClientName,
            raw.CarModel,
            raw.PlateNumber,
            raw.CreatedAt,
            raw.Status,
            raw.Services,
            raw.Services.Sum(s => s.Price));
    }
}