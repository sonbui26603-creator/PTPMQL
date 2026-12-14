using System.Data;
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
public sealed class UserRolesController(
    AppDbContext context,
    UserManager<ApplicationUser> userManager,
    RoleManager<IdentityRole> roleManager) : Controller
{
    private const int PageSize = 20;

    public async Task<IActionResult> Index(string? q, int page = 1)
    {
        var searchTerm = q?.Trim() ?? string.Empty;
        var query = userManager.Users.AsNoTracking();
        if (searchTerm.Length > 0)
        {
            query = query.Where(user =>
                user.Email!.Contains(searchTerm)
                || user.UserName!.Contains(searchTerm));
        }

        var totalCount = await query.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)PageSize));
        page = Math.Clamp(page, 1, totalPages);
        var users = await query
            .OrderBy(user => user.Email)
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .ToListAsync();

        var items = new List<UserRoleListItemViewModel>(users.Count);
        foreach (var user in users)
        {
            items.Add(new UserRoleListItemViewModel
            {
                Id = user.Id,
                Email = user.Email ?? user.UserName ?? user.Id,
                Roles = (await userManager.GetRolesAsync(user)).ToList()
            });
        }

        return View(new UserRoleIndexViewModel
        {
            Users = items,
            SearchTerm = searchTerm,
            PageIndex = page,
            TotalPages = totalPages
        });
    }

    [HttpGet]
    public async Task<IActionResult> Assign(string? id)
    {
        if (string.IsNullOrWhiteSpace(id))
            return NotFound();

        var user = await userManager.FindByIdAsync(id);
        if (user is null)
            return NotFound();

        var selectedRoles = await userManager.GetRolesAsync(user);
        return View(await CreateAssignmentModelAsync(user, selectedRoles));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Assign(AssignUserRolesViewModel model)
    {
        var user = await userManager.FindByIdAsync(model.UserId);
        if (user is null)
            return NotFound();

        var availableRoles = await roleManager.Roles
            .Select(role => role.Name!)
            .ToListAsync();
        var selectedRoles = model.SelectedRoles.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        var unknownRoles = selectedRoles
            .Where(selected => !availableRoles.Contains(selected, StringComparer.OrdinalIgnoreCase))
            .ToList();

        if (unknownRoles.Count > 0)
            ModelState.AddModelError(string.Empty, "Danh sách role chứa giá trị không hợp lệ.");

        var currentRoles = await userManager.GetRolesAsync(user);
        var currentIsAdmin = currentRoles.Contains(IdentitySeeder.AdminRole, StringComparer.OrdinalIgnoreCase);
        var willBeAdmin = selectedRoles.Contains(IdentitySeeder.AdminRole, StringComparer.OrdinalIgnoreCase);
        var currentUserId = userManager.GetUserId(User);

        if (currentIsAdmin && !willBeAdmin)
        {
            var admins = await userManager.GetUsersInRoleAsync(IdentitySeeder.AdminRole);
            if (admins.Count <= 1)
                ModelState.AddModelError(string.Empty, "Không thể gỡ role Admin cuối cùng trong hệ thống.");

            if (string.Equals(user.Id, currentUserId, StringComparison.Ordinal))
                ModelState.AddModelError(string.Empty, "Không thể tự gỡ role Admin khỏi tài khoản đang đăng nhập.");
        }

        if (!ModelState.IsValid)
            return View(await CreateAssignmentModelAsync(user, selectedRoles));

        await using var transaction = await context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        currentRoles = await userManager.GetRolesAsync(user);
        currentIsAdmin = currentRoles.Contains(IdentitySeeder.AdminRole, StringComparer.OrdinalIgnoreCase);
        willBeAdmin = selectedRoles.Contains(IdentitySeeder.AdminRole, StringComparer.OrdinalIgnoreCase);
        if (currentIsAdmin && !willBeAdmin
            && (await userManager.GetUsersInRoleAsync(IdentitySeeder.AdminRole)).Count <= 1)
        {
            await transaction.RollbackAsync();
            ModelState.AddModelError(string.Empty, "Không thể gỡ role Admin cuối cùng trong hệ thống.");
            return View(await CreateAssignmentModelAsync(user, selectedRoles));
        }

        foreach (var role in currentRoles.Except(selectedRoles, StringComparer.OrdinalIgnoreCase))
        {
            var result = await userManager.RemoveFromRoleAsync(user, role);
            if (!result.Succeeded)
            {
                await transaction.RollbackAsync();
                AddErrors(result);
                return View(await CreateAssignmentModelAsync(user, selectedRoles));
            }
        }

        foreach (var role in selectedRoles.Except(currentRoles, StringComparer.OrdinalIgnoreCase))
        {
            var result = await userManager.AddToRoleAsync(user, role);
            if (!result.Succeeded)
            {
                await transaction.RollbackAsync();
                AddErrors(result);
                return View(await CreateAssignmentModelAsync(user, selectedRoles));
            }
        }

        await transaction.CommitAsync();
        TempData["StatusMessage"] = $"Đã cập nhật role cho {user.Email}.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<AssignUserRolesViewModel> CreateAssignmentModelAsync(
        ApplicationUser user,
        IEnumerable<string> selectedRoles)
    {
        return new AssignUserRolesViewModel
        {
            UserId = user.Id,
            Email = user.Email ?? user.UserName ?? user.Id,
            SelectedRoles = selectedRoles.ToList(),
            AvailableRoles = await roleManager.Roles
                .OrderBy(role => role.Name)
                .Select(role => role.Name!)
                .ToListAsync()
        };
    }

    private void AddErrors(IdentityResult result)
    {
        foreach (var error in result.Errors)
            ModelState.AddModelError(string.Empty, error.Description);
    }
}
