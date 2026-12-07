using System.ComponentModel.DataAnnotations;

namespace CarService.BLL.Dtos;

public record MeDto(
    int UserId,
    string Email,
    string Role,
    int? ClientId,
    string? FullName,
    string? Phone);

public record UserListItemDto(
    int Id,
    string Email,
    string Role,
    bool IsActive,
    DateTime CreatedAt);

public record ChangeRoleDto(
    [Required, RegularExpression("^(Admin|Staff|Customer)$",
        ErrorMessage = "Роль має бути: Admin, Staff або Customer")]
    string Role);