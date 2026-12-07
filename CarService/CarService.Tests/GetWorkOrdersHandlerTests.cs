using CarService.BLL.Dtos;
using CarService.BLL.Features.WorkOrders;
using CarService.DAL.Entities;

namespace CarService.Tests;

public class GetWorkOrdersHandlerTests : IDisposable
{
    private readonly TestDb _db = new();
    public void Dispose() => _db.Dispose();

    [Fact]
    public async Task Handle_Customer_ReturnsOnlyOwnWorkOrders()
    {
        var me = TestData.AddClient(_db.Context, userId: 10);
        var own1 = TestData.AddWorkOrder(_db.Context, me);
        var own2 = TestData.AddWorkOrder(_db.Context, me);
        TestData.AddWorkOrder(_db.Context, TestData.AddClient(_db.Context, userId: 20));
        await _db.Context.SaveChangesAsync();

        var handler = new GetWorkOrdersHandler(_db.Context, TestData.CurrentUser(10, RoleNames.Customer));

        var result = await handler.Handle(
            new GetWorkOrdersQuery(new WorkOrderQuery()), CancellationToken.None);

        Assert.Equal(2, result.TotalCount);
        Assert.Equal(new[] { own1.Id, own2.Id }, result.Items.Select(w => w.Id).Order());
    }

    [Fact]
    public async Task Handle_Staff_ReturnsAllWorkOrders()
    {
        TestData.AddWorkOrder(_db.Context, TestData.AddClient(_db.Context, userId: 10));
        TestData.AddWorkOrder(_db.Context, TestData.AddClient(_db.Context, userId: 20));
        TestData.AddWorkOrder(_db.Context, TestData.AddClient(_db.Context));
        await _db.Context.SaveChangesAsync();

        var handler = new GetWorkOrdersHandler(_db.Context, TestData.CurrentUser(1, RoleNames.Staff));

        var result = await handler.Handle(
            new GetWorkOrdersQuery(new WorkOrderQuery()), CancellationToken.None);

        Assert.Equal(3, result.TotalCount);
    }
}