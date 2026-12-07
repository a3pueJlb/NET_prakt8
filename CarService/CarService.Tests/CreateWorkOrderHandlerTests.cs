using CarService.BLL.Common;
using CarService.BLL.Dtos;
using CarService.BLL.Features.WorkOrders;
using CarService.DAL.Entities;
using Microsoft.EntityFrameworkCore;

namespace CarService.Tests;

public class CreateWorkOrderHandlerTests : IDisposable
{
    private readonly TestDb _db = new();
    public void Dispose() => _db.Dispose();

    [Fact]
    public async Task Handle_Customer_CreatesWorkOrderWithClockTime()
    {
        var fixedNow = new DateTime(2026, 12, 7, 14, 0, 0, DateTimeKind.Utc);
        var client = TestData.AddClient(_db.Context, userId: 10);
        await _db.Context.SaveChangesAsync();

        var handler = new CreateWorkOrderHandler(
            _db.Context,
            TestData.CurrentUser(10, RoleNames.Customer),
            TestData.Clock(fixedNow));

        var result = await handler.Handle(
            new CreateWorkOrderCommand(new CreateWorkOrderDto(null, "Skoda Octavia", "АВ1122СН")),
            CancellationToken.None);

        _db.Context.ChangeTracker.Clear();
        var saved = await _db.Context.WorkOrders.SingleAsync(w => w.Id == result.Id);
        Assert.Equal(client.Id, saved.ClientId);
        Assert.Equal(fixedNow, saved.CreatedAt);
        Assert.Equal(WorkOrderStatus.New, saved.Status);
    }

    [Fact]
    public async Task Handle_ActiveOrderForSamePlateExists_ThrowsConflict()
    {
        var client = TestData.AddClient(_db.Context);
        TestData.AddWorkOrder(_db.Context, client, WorkOrderStatus.InProgress, plateNumber: "АВ5555СН");
        await _db.Context.SaveChangesAsync();

        var handler = new CreateWorkOrderHandler(
            _db.Context,
            TestData.CurrentUser(1, RoleNames.Staff),
            TestData.Clock(DateTime.UtcNow));

        await Assert.ThrowsAsync<ConflictException>(() => handler.Handle(
            new CreateWorkOrderCommand(new CreateWorkOrderDto(client.Id, "Audi A6", "ав5555сн")),
            CancellationToken.None));
    }

    [Fact]
    public async Task Handle_CompletedOrderForSamePlateExists_AllowsNewOrder()
    {
        var client = TestData.AddClient(_db.Context);
        TestData.AddWorkOrder(_db.Context, client, WorkOrderStatus.Paid, plateNumber: "АВ7777СН");
        await _db.Context.SaveChangesAsync();

        var handler = new CreateWorkOrderHandler(
            _db.Context,
            TestData.CurrentUser(1, RoleNames.Staff),
            TestData.Clock(DateTime.UtcNow));

        var created = await handler.Handle(
            new CreateWorkOrderCommand(new CreateWorkOrderDto(client.Id, "Audi A6", "АВ7777СН")),
            CancellationToken.None);

        Assert.Equal(WorkOrderStatus.New, created.Status);
    }
}