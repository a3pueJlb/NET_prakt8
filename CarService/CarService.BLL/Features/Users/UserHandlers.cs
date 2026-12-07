using CarService.BLL.Common;
using CarService.BLL.Dtos;
using CarService.DAL.Data;
using CarService.DAL.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CarService.BLL.Features.Users;

public record GetUsersQuery(PageQuery Query) : IRequest<PagedResult<UserListItemDto>>;

public class GetUsersHandler : IRequestHandler<GetUsersQuery, PagedResult<UserListItemDto>>
{
    private readonly AppDbContext _db;
    public GetUsersHandler(AppDbContext db) => _db = db;

    public async Task<PagedResult<UserListItemDto>> Handle(
        GetUsersQuery request, CancellationToken ct) =>
        await _db.Users
            .AsNoTracking()
            .OrderBy(u => u.Id)
            .Select(u => new UserListItemDto(
                u.Id, u.Email, u.Role.Name, u.IsActive, u.CreatedAt))
            .ToPagedResultAsync(request.Query, ct);
}

public record ChangeUserRoleCommand(int UserId, ChangeRoleDto Dto) : IRequest;

public class ChangeUserRoleHandler : IRequestHandler<ChangeUserRoleCommand>
{
    private readonly AppDbContext _db;
    private readonly ICurrentUser _currentUser;

    public ChangeUserRoleHandler(AppDbContext db, ICurrentUser currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task Handle(ChangeUserRoleCommand request, CancellationToken ct)
    {
        var user = await _db.Users.FindAsync([request.UserId], ct)
            ?? throw new NotFoundException("Користувач", request.UserId);

        if (request.UserId == _currentUser.UserId && request.Dto.Role != RoleNames.Admin)
        {
            throw new ConflictException("Не можна зняти роль Admin із себе");
        }

        var role = await _db.Roles.FirstAsync(r => r.Name == request.Dto.Role, ct);
        user.RoleId = role.Id;

        await _db.SaveChangesAsync(ct);
    }
}