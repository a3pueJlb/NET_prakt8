using CarService.BLL.Common;
using CarService.BLL.Features.WorkOrders;
using CarService.DAL.Entities;
using Microsoft.EntityFrameworkCore;

namespace CarService.Tests;

public class StartWorkOrderHandlerTests : IDisposable
{
    private readonly TestDb _db = new();
    public void Dispose() => _db.Dispose();

    [Fact]
    public async Task Handle_NonEmptyNewWorkOrder_ChangesStatusToInProgress()
    {
        var service = TestData.AddService(_db.Context);
        var client = TestData.AddClient(_db.Context);
        var order = TestData.AddWorkOrder(_db.Context, client, WorkOrderStatus.New);
        order.Lines.Add(new WorkOrderLine { Service = service, Price = service.Price });
        await _db.Context.SaveChangesAsync();

        var handler = new StartWorkOrderHandler(_db.Context, TestData.CurrentUser(1, RoleNames.Staff));

        await handler.Handle(new StartWorkOrderCommand(order.Id), CancellationToken.None);

        _db.Context.ChangeTracker.Clear();
        var updated = await _db.Context.WorkOrders.SingleAsync(w => w.Id == order.Id);
        Assert.Equal(WorkOrderStatus.InProgress, updated.Status);
    }

    [Fact]
    public async Task Handle_WorkOrderNotFound_ThrowsNotFound()
    {
        var handler = new StartWorkOrderHandler(_db.Context, TestData.CurrentUser(1, RoleNames.Staff));

        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new StartWorkOrderCommand(999), CancellationToken.None));
    }

    [Fact]
    public async Task Handle_EmptyWorkOrder_ThrowsBusinessRule()
    {
        var client = TestData.AddClient(_db.Context);
        var order = TestData.AddWorkOrder(_db.Context, client, WorkOrderStatus.New);
        await _db.Context.SaveChangesAsync();

        var handler = new StartWorkOrderHandler(_db.Context, TestData.CurrentUser(1, RoleNames.Staff));

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            handler.Handle(new StartWorkOrderCommand(order.Id), CancellationToken.None));
    }
}