using CarService.BLL.Common;
using CarService.DAL.Data;
using CarService.DAL.Entities;
using Moq;

namespace CarService.Tests;

public static class TestData
{
    private static int _counter;

    public static Service AddService(AppDbContext db, string? code = null, decimal price = 1500m)
    {
        var n = Interlocked.Increment(ref _counter);
        var service = new Service
        {
            ServiceCategory = new ServiceCategory { Name = $"Категорія {n}" },
            Code = code ?? $"TS-{n:D3}",
            Name = $"Послуга {n}",
            Price = price,
            NormHours = 1.5m
        };
        db.Services.Add(service);
        return service;
    }

    public static Client AddClient(AppDbContext db, int? userId = null)
    {
        var n = Interlocked.Increment(ref _counter);
        var client = new Client
        {
            FullName = $"Клієнт {n}",
            Phone = $"+38067{n:D7}"
        };

        if (userId is not null)
        {
            client.User = new User
            {
                Id = userId.Value,
                Email = $"client{n}@test.com",
                PasswordHash = "-",
                RoleId = db.Roles.Single(r => r.Name == RoleNames.Customer).Id,
                CreatedAt = DateTime.UtcNow
            };
        }

        db.Clients.Add(client);
        return client;
    }

    public static WorkOrder AddWorkOrder(
        AppDbContext db,
        Client client,
        WorkOrderStatus status = WorkOrderStatus.New,
        string? plateNumber = null)
    {
        var n = Interlocked.Increment(ref _counter);
        var order = new WorkOrder
        {
            Client = client,
            CarModel = $"Toyota Corolla #{n}",
            PlateNumber = plateNumber ?? $"АВ{1000 + n:D4}СН",
            CreatedAt = new DateTime(2026, 12, 1, 9, 0, 0, DateTimeKind.Utc),
            Status = status
        };
        db.WorkOrders.Add(order);
        return order;
    }

    public static ICurrentUser CurrentUser(int userId, string role)
    {
        var mock = new Mock<ICurrentUser>();
        mock.Setup(u => u.UserId).Returns(userId);
        mock.Setup(u => u.Role).Returns(role);
        return mock.Object;
    }

    public static TimeProvider Clock(DateTime utcNow)
    {
        var mock = new Mock<TimeProvider>();
        mock.Setup(t => t.GetUtcNow()).Returns(new DateTimeOffset(utcNow, TimeSpan.Zero));
        return mock.Object;
    }
}