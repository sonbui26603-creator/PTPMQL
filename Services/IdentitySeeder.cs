using System.Security.Claims;
using DemoMVC.Models;
using DemoMVC.Services.Permissions;
using Microsoft.AspNetCore.Identity;

namespace DemoMVC.Services;

public static class IdentitySeeder
{
    public const string AdminRole = "Admin";
    public const string UserRole = "User";
    private const string UserPermissionSeedClaim = "permission-seed-version";

    public static async Task SeedAsync(
        RoleManager<IdentityRole> roleManager,
        UserManager<ApplicationUser> userManager,
        IConfiguration configuration,
        ILogger logger)
    {
        foreach (var roleName in new[] { AdminRole, UserRole })
        {
            if (await roleManager.RoleExistsAsync(roleName))
                continue;

            var result = await roleManager.CreateAsync(new IdentityRole(roleName));
            if (!result.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Không thể khởi tạo role {roleName}: {string.Join("; ", result.Errors.Select(error => error.Description))}");
            }
        }

        await SeedDefaultUserPermissionsAsync(roleManager);

        var email = configuration["Identity:AdminEmail"]?.Trim();
        var password = configuration["Identity:AdminPassword"];
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            logger.LogWarning(
                "Chưa khởi tạo tài khoản Admin mặc định. Hãy cấu hình Identity__AdminEmail và Identity__AdminPassword.");
            return;
        }

        var admin = await userManager.FindByEmailAsync(email);
        if (admin is null)
        {
            admin = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true
            };

            var createResult = await userManager.CreateAsync(admin, password);
            if (!createResult.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Không thể khởi tạo tài khoản Admin: {string.Join("; ", createResult.Errors.Select(error => error.Description))}");
            }
        }
        else if (!admin.EmailConfirmed)
        {
            admin.EmailConfirmed = true;
            var updateResult = await userManager.UpdateAsync(admin);
            if (!updateResult.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Không thể xác nhận email tài khoản Admin: {string.Join("; ", updateResult.Errors.Select(error => error.Description))}");
            }
        }

        if (!await userManager.IsInRoleAsync(admin, AdminRole))
        {
            var roleResult = await userManager.AddToRoleAsync(admin, AdminRole);
            if (!roleResult.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Không thể gán role Admin: {string.Join("; ", roleResult.Errors.Select(error => error.Description))}");
            }
        }
    }

    private static async Task SeedDefaultUserPermissionsAsync(
        RoleManager<IdentityRole> roleManager)
    {
        var userRole = await roleManager.FindByNameAsync(UserRole)
            ?? throw new InvalidOperationException("Role User chưa được khởi tạo.");
        var claims = await roleManager.GetClaimsAsync(userRole);
        if (claims.Any(claim => claim.Type == UserPermissionSeedClaim))
            return;

        foreach (var permission in PermissionCatalog.DefaultUserPermissions)
        {
            if (claims.Any(claim =>
                    claim.Type == PermissionAuthorizationHandler.PermissionClaimType
                    && claim.Value == permission.Name))
                continue;

            var result = await roleManager.AddClaimAsync(
                userRole,
                new Claim(PermissionAuthorizationHandler.PermissionClaimType, permission.Name));
            if (!result.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Không thể khởi tạo quyền mặc định cho role User: {string.Join("; ", result.Errors.Select(error => error.Description))}");
            }
        }

        var markerResult = await roleManager.AddClaimAsync(
            userRole,
            new Claim(UserPermissionSeedClaim, "1"));
        if (!markerResult.Succeeded)
        {
            throw new InvalidOperationException(
                $"Không thể đánh dấu khởi tạo quyền mặc định: {string.Join("; ", markerResult.Errors.Select(error => error.Description))}");
        }
    }
}
