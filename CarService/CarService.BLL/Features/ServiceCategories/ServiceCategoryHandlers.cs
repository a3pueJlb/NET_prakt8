using CarService.BLL.Common;
using CarService.BLL.Dtos;
using CarService.DAL.Data;
using CarService.DAL.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CarService.BLL.Features.ServiceCategories;

public record GetServiceCategoriesQuery : IRequest<List<ServiceCategoryDto>>;

public class GetServiceCategoriesHandler
    : IRequestHandler<GetServiceCategoriesQuery, List<ServiceCategoryDto>>
{
    private readonly AppDbContext _db;
    public GetServiceCategoriesHandler(AppDbContext db) => _db = db;

    public async Task<List<ServiceCategoryDto>> Handle(
        GetServiceCategoriesQuery request, CancellationToken ct) =>
        await _db.ServiceCategories
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new ServiceCategoryDto(c.Id, c.Name, c.Description))
            .ToListAsync(ct);
}

public record GetServiceCategoryByIdQuery(int Id) : IRequest<ServiceCategoryDto>;

public class GetServiceCategoryByIdHandler
    : IRequestHandler<GetServiceCategoryByIdQuery, ServiceCategoryDto>
{
    private readonly AppDbContext _db;
    public GetServiceCategoryByIdHandler(AppDbContext db) => _db = db;

    public async Task<ServiceCategoryDto> Handle(
        GetServiceCategoryByIdQuery request, CancellationToken ct)
    {
        var category = await _db.ServiceCategories.FindAsync([request.Id], ct)
            ?? throw new NotFoundException("Категорія послуг", request.Id);

        return new ServiceCategoryDto(category.Id, category.Name, category.Description);
    }
}

public record GetServiceCategoryServicesQuery(int CategoryId) : IRequest<List<ServiceListItemDto>>;

public class GetServiceCategoryServicesHandler
    : IRequestHandler<GetServiceCategoryServicesQuery, List<ServiceListItemDto>>
{
    private readonly AppDbContext _db;
    public GetServiceCategoryServicesHandler(AppDbContext db) => _db = db;

    public async Task<List<ServiceListItemDto>> Handle(
        GetServiceCategoryServicesQuery request, CancellationToken ct)
    {
        if (!await _db.ServiceCategories.AnyAsync(c => c.Id == request.CategoryId, ct))
        {
            throw new NotFoundException("Категорія послуг", request.CategoryId);
        }

        return await _db.Services
            .AsNoTracking()
            .Where(s => s.ServiceCategoryId == request.CategoryId)
            .OrderBy(s => s.Code)
            .Select(s => new ServiceListItemDto(
                s.Id, s.Code, s.Name, s.ServiceCategory.Name, s.Price, s.NormHours))
            .ToListAsync(ct);
    }
}

public record CreateServiceCategoryCommand(SaveServiceCategoryDto Dto) : IRequest<ServiceCategoryDto>;

public class CreateServiceCategoryHandler
    : IRequestHandler<CreateServiceCategoryCommand, ServiceCategoryDto>
{
    private readonly AppDbContext _db;
    public CreateServiceCategoryHandler(AppDbContext db) => _db = db;

    public async Task<ServiceCategoryDto> Handle(
        CreateServiceCategoryCommand request, CancellationToken ct)
    {
        string normalizedName = request.Dto.Name.Trim();

        if (await _db.ServiceCategories.AnyAsync(c => c.Name == normalizedName, ct))
        {
            throw new ConflictException($"Категорія послуг із назвою «{normalizedName}» уже існує.");
        }

        var category = new ServiceCategory
        {
            Name = normalizedName,
            Description = string.IsNullOrWhiteSpace(request.Dto.Description)
                ? null
                : request.Dto.Description.Trim()
        };

        _db.ServiceCategories.Add(category);
        await _db.SaveChangesAsync(ct);

        return new ServiceCategoryDto(category.Id, category.Name, category.Description);
    }
}

public record UpdateServiceCategoryCommand(int Id, SaveServiceCategoryDto Dto) : IRequest;

public class UpdateServiceCategoryHandler : IRequestHandler<UpdateServiceCategoryCommand>
{
    private readonly AppDbContext _db;
    public UpdateServiceCategoryHandler(AppDbContext db) => _db = db;

    public async Task Handle(UpdateServiceCategoryCommand request, CancellationToken ct)
    {
        var category = await _db.ServiceCategories.FindAsync([request.Id], ct)
            ?? throw new NotFoundException("Категорія послуг", request.Id);

        string normalizedName = request.Dto.Name.Trim();

        if (await _db.ServiceCategories.AnyAsync(
                c => c.Id != request.Id && c.Name == normalizedName, ct))
        {
            throw new ConflictException($"Категорія послуг із назвою «{normalizedName}» уже існує.");
        }

        category.Name = normalizedName;
        category.Description = string.IsNullOrWhiteSpace(request.Dto.Description)
            ? null
            : request.Dto.Description.Trim();

        await _db.SaveChangesAsync(ct);
    }
}

public record DeleteServiceCategoryCommand(int Id) : IRequest;

public class DeleteServiceCategoryHandler : IRequestHandler<DeleteServiceCategoryCommand>
{
    private readonly AppDbContext _db;
    public DeleteServiceCategoryHandler(AppDbContext db) => _db = db;

    public async Task Handle(DeleteServiceCategoryCommand request, CancellationToken ct)
    {
        var category = await _db.ServiceCategories.FindAsync([request.Id], ct)
            ?? throw new NotFoundException("Категорія послуг", request.Id);

        if (await _db.Services.AnyAsync(s => s.ServiceCategoryId == request.Id, ct))
        {
            throw new ConflictException(
                $"Неможливо видалити категорію з id {request.Id}, оскільки в ній є послуги.");
        }

        _db.ServiceCategories.Remove(category);
        await _db.SaveChangesAsync(ct);
    }
}