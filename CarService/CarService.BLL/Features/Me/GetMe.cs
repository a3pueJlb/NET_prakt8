using CarService.BLL.Common;
using CarService.BLL.Dtos;
using CarService.DAL.Data;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CarService.BLL.Features.Me;

public record GetMeQuery : IRequest<MeDto>;

public class GetMeHandler : IRequestHandler<GetMeQuery, MeDto>
{
    private readonly AppDbContext _db;
    private readonly ICurrentUser _currentUser;

    public GetMeHandler(AppDbContext db, ICurrentUser currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<MeDto> Handle(GetMeQuery request, CancellationToken ct)
    {
        int userId = _currentUser.UserId;

        var user = await _db.Users
            .AsNoTracking()
            .Include(u => u.Role)
            .FirstOrDefaultAsync(u => u.Id == userId, ct)
            ?? throw new NotFoundException("Користувач", userId);

        var client = await _db.Clients
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.UserId == userId, ct);

        return new MeDto(
            user.Id,
            user.Email,
            user.Role.Name,
            client?.Id,
            client?.FullName,
            client?.Phone);
    }
}