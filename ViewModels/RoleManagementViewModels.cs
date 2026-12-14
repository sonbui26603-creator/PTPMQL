using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace DemoMVC.ViewModels;

public sealed class RoleListItemViewModel
{
    public string Id { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public int UserCount { get; init; }
    public int PermissionCount { get; init; }
    public bool IsSystemRole { get; init; }
}

public sealed class RoleEditViewModel
{
    public string? Id { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập tên role.")]
    [StringLength(50, MinimumLength = 2, ErrorMessage = "Tên role phải từ 2 đến 50 ký tự.")]
    [RegularExpression(@"^[\p{L}\p{N}_. -]+$", ErrorMessage = "Tên role chỉ được chứa chữ, số, dấu cách, dấu chấm, gạch dưới hoặc gạch ngang.")]
    [Display(Name = "Tên role")]
    public string Name { get; set; } = string.Empty;
}

public sealed class RolePermissionViewModel
{
    public string RoleId { get; set; } = string.Empty;

    [BindNever]
    public string RoleName { get; set; } = string.Empty;

    public List<string> SelectedPermissions { get; set; } = [];
}

public sealed class RolePermissionOptionViewModel
{
    public string Name { get; init; } = string.Empty;
    public string DisplayName { get; init; } = string.Empty;
    public string Controller { get; init; } = string.Empty;
    public string Action => Name[(Name.LastIndexOf('.') + 1)..];
    public bool IsSelected { get; init; }
}

public sealed class UserRoleListItemViewModel
{
    public string Id { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public IReadOnlyList<string> Roles { get; init; } = [];
}

public sealed class UserRoleIndexViewModel
{
    public IReadOnlyList<UserRoleListItemViewModel> Users { get; init; } = [];
    public string SearchTerm { get; init; } = string.Empty;
    public int PageIndex { get; init; }
    public int TotalPages { get; init; }
}

public sealed class AssignUserRolesViewModel
{
    public string UserId { get; set; } = string.Empty;

    [BindNever]
    public string Email { get; set; } = string.Empty;

    public List<string> SelectedRoles { get; set; } = [];

    [BindNever]
    public IReadOnlyList<string> AvailableRoles { get; set; } = [];
}
