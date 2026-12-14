using DemoMVC.Models;
using Microsoft.AspNetCore.Identity;

namespace DemoMVC.Services;

public static class IdentitySeeder
{
    public const string AdminRole = "Admin";
    public const string UserRole = "User";

    public static async Task SeedAsync(
        RoleManager<IdentityRole> roleManager,
        UserManager<ApplicationUser> userManager,
        IConfiguration configuration,
        ILogger logger)
    {
        foreach (var role in new[] { AdminRole, UserRole })
        {
            if (await roleManager.RoleExistsAsync(role))
                continue;

            var result = await roleManager.CreateAsync(new IdentityRole(role));
            if (!result.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Không thể khởi tạo role {role}: {string.Join("; ", result.Errors.Select(error => error.Description))}");
            }
        }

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
}
