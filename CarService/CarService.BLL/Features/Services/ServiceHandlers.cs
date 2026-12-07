using CarService.BLL.Common;
using CarService.BLL.Dtos;
using CarService.BLL.Pricing;
using CarService.DAL.Data;
using CarService.DAL.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CarService.BLL.Features.Services;

public record GetServicesQuery(ServiceQuery Query) : IRequest<PagedResult<ServiceListItemDto>>;

public class GetServicesHandler : IRequestHandler<GetServicesQuery, PagedResult<ServiceListItemDto>>
{
    private readonly AppDbContext _db;
    public GetServicesHandler(AppDbContext db) => _db = db;

    public async Task<PagedResult<ServiceListItemDto>> Handle(
        GetServicesQuery request, CancellationToken ct)
    {
        var query = request.Query;
        IQueryable<Service> services = _db.Services.AsNoTracking();

        if (query.CategoryId is not null)
        {
            services = services.Where(s => s.ServiceCategoryId == query.CategoryId);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            string search = query.Search.Trim().ToLower();
            services = services.Where(s =>
                s.Name.ToLower().Contains(search) ||
                s.Code.ToLower().Contains(search));
        }

        services = (query.SortBy, query.Desc) switch
        {
            ("price", false) => services.OrderBy(s => s.Price).ThenBy(s => s.Id),
            ("price", true) => services.OrderByDescending(s => s.Price).ThenBy(s => s.Id),
            ("normHours", false) => services.OrderBy(s => s.NormHours).ThenBy(s => s.Id),
            ("normHours", true) => services.OrderByDescending(s => s.NormHours).ThenBy(s => s.Id),
            (_, true) => services.OrderByDescending(s => s.Code).ThenBy(s => s.Id),
            _ => services.OrderBy(s => s.Code).ThenBy(s => s.Id),
        };

        return await services
            .Select(s => new ServiceListItemDto(
                s.Id, s.Code, s.Name, s.ServiceCategory.Name, s.Price, s.NormHours))
            .ToPagedResultAsync(query, ct);
    }
}

public record GetServiceByIdQuery(int Id) : IRequest<ServiceDetailsDto>;

public class GetServiceByIdHandler : IRequestHandler<GetServiceByIdQuery, ServiceDetailsDto>
{
    private readonly AppDbContext _db;
    public GetServiceByIdHandler(AppDbContext db) => _db = db;

    public async Task<ServiceDetailsDto> Handle(GetServiceByIdQuery request, CancellationToken ct)
    {
        var service = await _db.Services
            .AsNoTracking()
            .Where(s => s.Id == request.Id)
            .Select(s => new ServiceDetailsDto(
                s.Id, s.Code, s.Name, s.Price, s.NormHours,
                s.ServiceCategoryId, s.ServiceCategory.Name))
            .FirstOrDefaultAsync(ct);

        return service ?? throw new NotFoundException("Послуга", request.Id);
    }
}

public record GetServiceByCodeQuery(string Code) : IRequest<ServiceDetailsDto>;

public class GetServiceByCodeHandler : IRequestHandler<GetServiceByCodeQuery, ServiceDetailsDto>
{
    private readonly AppDbContext _db;
    public GetServiceByCodeHandler(AppDbContext db) => _db = db;

    public async Task<ServiceDetailsDto> Handle(GetServiceByCodeQuery request, CancellationToken ct)
    {
        string normalizedCode = request.Code.Trim().ToUpperInvariant();

        var service = await _db.Services
            .AsNoTracking()
            .Where(s => s.Code.ToUpper() == normalizedCode)
            .Select(s => new ServiceDetailsDto(
                s.Id, s.Code, s.Name, s.Price, s.NormHours,
                s.ServiceCategoryId, s.ServiceCategory.Name))
            .FirstOrDefaultAsync(ct);

        return service ?? throw new NotFoundException("Послуга", normalizedCode);
    }
}

public record GetServiceEstimateQuery(int Id) : IRequest<ServiceEstimateDto>;

public class GetServiceEstimateHandler : IRequestHandler<GetServiceEstimateQuery, ServiceEstimateDto>
{
    private readonly AppDbContext _db;
    private readonly IServicePriceCalculator _calculator;

    public GetServiceEstimateHandler(AppDbContext db, IServicePriceCalculator calculator)
    {
        _db = db;
        _calculator = calculator;
    }

    public async Task<ServiceEstimateDto> Handle(GetServiceEstimateQuery request, CancellationToken ct)
    {
        var service = await _db.Services.FindAsync([request.Id], ct)
            ?? throw new NotFoundException("Послуга", request.Id);

        return new ServiceEstimateDto(
            service.Id,
            service.Code,
            service.Name,
            service.Price,
            _calculator.CalculateWithVat(service.Price),
            _calculator.FormatPriceSummary(service.Code, service.Price, service.NormHours));
    }
}

public record CreateServiceCommand(SaveServiceDto Dto) : IRequest<ServiceDetailsDto>;

public class CreateServiceHandler : IRequestHandler<CreateServiceCommand, ServiceDetailsDto>
{
    private readonly AppDbContext _db;
    public CreateServiceHandler(AppDbContext db) => _db = db;

    public async Task<ServiceDetailsDto> Handle(CreateServiceCommand request, CancellationToken ct)
    {
        var dto = request.Dto;

        if (!await _db.ServiceCategories.AnyAsync(c => c.Id == dto.ServiceCategoryId, ct))
        {
            throw new NotFoundException("Категорія послуг", dto.ServiceCategoryId);
        }

        string normalizedCode = dto.Code.Trim().ToUpperInvariant();

        if (await _db.Services.AnyAsync(s => s.Code.ToUpper() == normalizedCode, ct))
        {
            throw new ConflictException($"Послуга з кодом «{normalizedCode}» уже існує.");
        }

        var service = new Service
        {
            ServiceCategoryId = dto.ServiceCategoryId,
            Code = normalizedCode,
            Name = dto.Name.Trim(),
            Price = dto.Price,
            NormHours = dto.NormHours
        };

        _db.Services.Add(service);
        await _db.SaveChangesAsync(ct);

        return await _db.Services
            .AsNoTracking()
            .Where(s => s.Id == service.Id)
            .Select(s => new ServiceDetailsDto(
                s.Id, s.Code, s.Name, s.Price, s.NormHours,
                s.ServiceCategoryId, s.ServiceCategory.Name))
            .FirstAsync(ct);
    }
}

public record UpdateServiceCommand(int Id, SaveServiceDto Dto) : IRequest;

public class UpdateServiceHandler : IRequestHandler<UpdateServiceCommand>
{
    private readonly AppDbContext _db;
    public UpdateServiceHandler(AppDbContext db) => _db = db;

    public async Task Handle(UpdateServiceCommand request, CancellationToken ct)
    {
        var dto = request.Dto;

        var service = await _db.Services.FindAsync([request.Id], ct)
            ?? throw new NotFoundException("Послуга", request.Id);

        if (!await _db.ServiceCategories.AnyAsync(c => c.Id == dto.ServiceCategoryId, ct))
        {
            throw new NotFoundException("Категорія послуг", dto.ServiceCategoryId);
        }

        string normalizedCode = dto.Code.Trim().ToUpperInvariant();

        if (await _db.Services.AnyAsync(
                s => s.Id != request.Id && s.Code.ToUpper() == normalizedCode, ct))
        {
            throw new ConflictException($"Послуга з кодом «{normalizedCode}» уже існує.");
        }

        service.ServiceCategoryId = dto.ServiceCategoryId;
        service.Code = normalizedCode;
        service.Name = dto.Name.Trim();
        service.Price = dto.Price;
        service.NormHours = dto.NormHours;

        await _db.SaveChangesAsync(ct);
    }
}

public record DeleteServiceCommand(int Id) : IRequest;

public class DeleteServiceHandler : IRequestHandler<DeleteServiceCommand>
{
    private readonly AppDbContext _db;
    public DeleteServiceHandler(AppDbContext db) => _db = db;

    public async Task Handle(DeleteServiceCommand request, CancellationToken ct)
    {
        var service = await _db.Services.FindAsync([request.Id], ct)
            ?? throw new NotFoundException("Послуга", request.Id);

        if (await _db.WorkOrderLines.AnyAsync(l => l.ServiceId == request.Id, ct))
        {
            throw new ConflictException(
                $"Неможливо видалити послугу з id {request.Id}, оскільки вона використовується у замовленнях.");
        }

        _db.Services.Remove(service);
        await _db.SaveChangesAsync(ct);
    }
}