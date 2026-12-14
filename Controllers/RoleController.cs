using System.Security.Claims;
using DemoMVC.Data;
using DemoMVC.Models;
using DemoMVC.Services;
using DemoMVC.Services.Permissions;
using DemoMVC.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DemoMVC.Controllers;

[Authorize(Policy = PermissionPolicies.AdminOnly)]
public sealed class RoleController(
    AppDbContext context,
    RoleManager<IdentityRole> roleManager,
    UserManager<ApplicationUser> userManager) : Controller
{
    private static readonly HashSet<string> SystemRoles =
        new([IdentitySeeder.AdminRole, IdentitySeeder.UserRole], StringComparer.OrdinalIgnoreCase);

    public async Task<IActionResult> Index()
    {
        var roles = await roleManager.Roles.OrderBy(role => role.Name).ToListAsync();
        var model = new List<RoleListItemViewModel>(roles.Count);

        foreach (var role in roles)
        {
            var claims = await roleManager.GetClaimsAsync(role);
            var userCount = (await userManager.GetUsersInRoleAsync(role.Name!)).Count;
            model.Add(new RoleListItemViewModel
            {
                Id = role.Id,
                Name = role.Name!,
                UserCount = userCount,
                PermissionCount = claims.Count(claim => claim.Type == PermissionAuthorizationHandler.PermissionClaimType),
                IsSystemRole = SystemRoles.Contains(role.Name!)
            });
        }

        return View(model);
    }

    [HttpGet]
    public IActionResult Create() => View(new RoleEditViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(RoleEditViewModel model)
    {
        NormalizeRoleName(model);
        TryValidateModel(model);
        if (ModelState.IsValid && await roleManager.RoleExistsAsync(model.Name))
            ModelState.AddModelError(nameof(model.Name), "Tên role đã tồn tại.");

        if (!ModelState.IsValid)
            return View(model);

        var result = await roleManager.CreateAsync(new IdentityRole(model.Name));
        if (!result.Succeeded)
        {
            AddErrors(result);
            return View(model);
        }

        TempData["StatusMessage"] = $"Đã tạo role {model.Name}. Hãy cấp quyền action cho role trước khi gán role này cho người dùng.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(string? id)
    {
        if (string.IsNullOrWhiteSpace(id))
            return NotFound();

        var role = await roleManager.FindByIdAsync(id);
        if (role is null)
            return NotFound();

        if (IsSystemRole(role.Name))
        {
            TempData["StatusMessage"] = "Không thể đổi tên role hệ thống.";
            return RedirectToAction(nameof(Index));
        }

        return View(new RoleEditViewModel { Id = role.Id, Name = role.Name ?? string.Empty });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(string id, RoleEditViewModel model)
    {
        if (id != model.Id)
            return BadRequest();

        var role = await roleManager.FindByIdAsync(id);
        if (role is null)
            return NotFound();

        if (IsSystemRole(role.Name))
        {
            TempData["StatusMessage"] = "Không thể đổi tên role hệ thống.";
            return RedirectToAction(nameof(Index));
        }

        NormalizeRoleName(model);
        TryValidateModel(model);
        var existingRole = ModelState.IsValid ? await roleManager.FindByNameAsync(model.Name) : null;
        if (existingRole is not null && existingRole.Id != role.Id)
            ModelState.AddModelError(nameof(model.Name), "Tên role đã tồn tại.");

        if (!ModelState.IsValid)
            return View(model);

        role.Name = model.Name;
        var result = await roleManager.UpdateAsync(role);
        if (!result.Succeeded)
        {
            AddErrors(result);
            return View(model);
        }

        TempData["StatusMessage"] = "Đã cập nhật tên role.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(string id)
    {
        var role = await roleManager.FindByIdAsync(id);
        if (role is null)
            return NotFound();

        if (IsSystemRole(role.Name))
        {
            TempData["StatusMessage"] = "Không thể xóa role hệ thống Admin hoặc User.";
            return RedirectToAction(nameof(Index));
        }

        var users = await userManager.GetUsersInRoleAsync(role.Name!);
        if (users.Count > 0)
        {
            TempData["StatusMessage"] = "Không thể xóa role đang được gán. Hãy gỡ role khỏi tất cả người dùng trước.";
            return RedirectToAction(nameof(Index));
        }

        var result = await roleManager.DeleteAsync(role);
        if (!result.Succeeded)
        {
            TempData["StatusMessage"] = string.Join("; ", result.Errors.Select(error => error.Description));
            return RedirectToAction(nameof(Index));
        }

        TempData["StatusMessage"] = "Đã xóa role.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Permissions(string? id)
    {
        if (string.IsNullOrWhiteSpace(id))
            return NotFound();

        var role = await roleManager.FindByIdAsync(id);
        if (role is null)
            return NotFound();

        if (string.Equals(role.Name, IdentitySeeder.AdminRole, StringComparison.OrdinalIgnoreCase))
        {
            TempData["StatusMessage"] = "Role Admin luôn có toàn quyền và không cần cấu hình permission.";
            return RedirectToAction(nameof(Index));
        }

        var claims = await roleManager.GetClaimsAsync(role);
        var selected = claims
            .Where(claim => claim.Type == PermissionAuthorizationHandler.PermissionClaimType)
            .Select(claim => claim.Value)
            .ToHashSet(StringComparer.Ordinal);

        ViewBag.PermissionOptions = PermissionCatalog.All
            .Select(permission => new RolePermissionOptionViewModel
            {
                Name = permission.Name,
                DisplayName = permission.DisplayName,
                Controller = permission.Controller,
                IsSelected = selected.Contains(permission.Name)
            })
            .ToList();

        return View(new RolePermissionViewModel { RoleId = role.Id, RoleName = role.Name! });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Permissions(RolePermissionViewModel model)
    {
        var role = await roleManager.FindByIdAsync(model.RoleId);
        if (role is null)
            return NotFound();

        if (string.Equals(role.Name, IdentitySeeder.AdminRole, StringComparison.OrdinalIgnoreCase))
        {
            TempData["StatusMessage"] = "Role Admin luôn có toàn quyền và không thể thay đổi permission.";
            return RedirectToAction(nameof(Index));
        }

        var selected = (model.SelectedPermissions ?? []).ToHashSet(StringComparer.Ordinal);
        var invalidPermissions = selected.Where(permission => !PermissionCatalog.Names.Contains(permission)).ToList();
        if (invalidPermissions.Count > 0)
            return BadRequest("Danh sách quyền chứa permission không hợp lệ.");

        await using var transaction = await context.Database.BeginTransactionAsync();
        var currentClaims = await roleManager.GetClaimsAsync(role);
        var currentPermissions = currentClaims
            .Where(claim => claim.Type == PermissionAuthorizationHandler.PermissionClaimType)
            .ToList();

        foreach (var claim in currentPermissions.Where(claim => !selected.Contains(claim.Value)))
        {
            var result = await roleManager.RemoveClaimAsync(role, claim);
            if (!result.Succeeded)
            {
                await transaction.RollbackAsync();
                AddErrors(result);
                await LoadPermissionOptionsAsync(model, role, selected);
                return View(model);
            }
        }

        var existing = currentPermissions.Select(claim => claim.Value).ToHashSet(StringComparer.Ordinal);
        foreach (var permission in selected.Where(permission => !existing.Contains(permission)))
        {
            var result = await roleManager.AddClaimAsync(
                role,
                new Claim(PermissionAuthorizationHandler.PermissionClaimType, permission));
            if (!result.Succeeded)
            {
                await transaction.RollbackAsync();
                AddErrors(result);
                await LoadPermissionOptionsAsync(model, role, selected);
                return View(model);
            }
        }

        await transaction.CommitAsync();
        TempData["StatusMessage"] = $"Đã cập nhật quyền cho role {role.Name}. Thay đổi có hiệu lực ngay.";
        return RedirectToAction(nameof(Index));
    }

    private Task LoadPermissionOptionsAsync(
        RolePermissionViewModel model,
        IdentityRole role,
        HashSet<string> selected)
    {
        model.RoleName = role.Name ?? string.Empty;
        ViewBag.PermissionOptions = PermissionCatalog.All
            .Select(permission => new RolePermissionOptionViewModel
            {
                Name = permission.Name,
                DisplayName = permission.DisplayName,
                Controller = permission.Controller,
                IsSelected = selected.Contains(permission.Name)
            })
            .ToList();
        return Task.CompletedTask;
    }

    private static bool IsSystemRole(string? roleName) =>
        roleName is not null && SystemRoles.Contains(roleName);

    private static void NormalizeRoleName(RoleEditViewModel model) =>
        model.Name = model.Name.Trim();

    private void AddErrors(IdentityResult result)
    {
        foreach (var error in result.Errors)
            ModelState.AddModelError(string.Empty, error.Description);
    }
}
