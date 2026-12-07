using CarService.BLL.Common;
using CarService.BLL.Dtos;
using CarService.BLL.Features.WorkOrders;
using CarService.DAL.Entities;
using Microsoft.EntityFrameworkCore;

namespace CarService.Tests;

public class AddWorkOrderLineHandlerTests : IDisposable
{
    private readonly TestDb _db = new();
    public void Dispose() => _db.Dispose();

    [Fact]
    public async Task Handle_ValidRequest_AddsLineAndCopiesPrice()
    {
        var service = TestData.AddService(_db.Context, code: "EN-001", price: 3650m);
        var client = TestData.AddClient(_db.Context);
        var order = TestData.AddWorkOrder(_db.Context, client, WorkOrderStatus.New);
        await _db.Context.SaveChangesAsync();

        var handler = new AddWorkOrderLineHandler(_db.Context, TestData.CurrentUser(1, RoleNames.Staff));

        var result = await handler.Handle(
            new AddWorkOrderLineCommand(order.Id, new AddWorkOrderLineDto(service.Id, "За регламентом")),
            CancellationToken.None);

        _db.Context.ChangeTracker.Clear();
        var saved = await _db.Context.WorkOrderLines.SingleAsync();
        Assert.Equal(result.Id, saved.Id);
        Assert.Equal(order.Id, saved.WorkOrderId);
        Assert.Equal(service.Id, saved.ServiceId);
        Assert.Equal(3650m, saved.Price);
    }

    [Fact]
    public async Task Handle_WorkOrderNotFound_ThrowsNotFound()
    {
        var service = TestData.AddService(_db.Context);
        await _db.Context.SaveChangesAsync();

        var handler = new AddWorkOrderLineHandler(_db.Context, TestData.CurrentUser(1, RoleNames.Staff));

        await Assert.ThrowsAsync<NotFoundException>(() => handler.Handle(
            new AddWorkOrderLineCommand(999, new AddWorkOrderLineDto(service.Id, null)),
            CancellationToken.None));
    }

    [Fact]
    public async Task Handle_DuplicateServiceInWorkOrder_ThrowsConflict()
    {
        var service = TestData.AddService(_db.Context, code: "EN-001");
        var client = TestData.AddClient(_db.Context);
        var order = TestData.AddWorkOrder(_db.Context, client, WorkOrderStatus.InProgress);
        order.Lines.Add(new WorkOrderLine { Service = service, Price = service.Price });
        await _db.Context.SaveChangesAsync();

        var handler = new AddWorkOrderLineHandler(_db.Context, TestData.CurrentUser(1, RoleNames.Staff));

        await Assert.ThrowsAsync<ConflictException>(() => handler.Handle(
            new AddWorkOrderLineCommand(order.Id, new AddWorkOrderLineDto(service.Id, null)),
            CancellationToken.None));
    }
}