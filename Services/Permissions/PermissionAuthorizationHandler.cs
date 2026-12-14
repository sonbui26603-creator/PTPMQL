using DemoMVC.Services;
using DemoMVC.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;

namespace DemoMVC.Services.Permissions;

public sealed class PermissionAuthorizationHandler(
    UserManager<ApplicationUser> userManager,
    RoleManager<IdentityRole> roleManager) : AuthorizationHandler<PermissionRequirement>
{
    public const string PermissionClaimType = "permission";

    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        PermissionRequirement requirement)
    {
        var user = await userManager.GetUserAsync(context.User);
        if (user is null)
            return;

        var roleNames = await userManager.GetRolesAsync(user);
        if (roleNames.Contains(IdentitySeeder.AdminRole, StringComparer.OrdinalIgnoreCase))
        {
            context.Succeed(requirement);
            return;
        }

        foreach (var roleName in roleNames)
        {
            var role = await roleManager.FindByNameAsync(roleName);
            if (role is null)
                continue;

            var claims = await roleManager.GetClaimsAsync(role);
            if (claims.Any(claim =>
                    claim.Type == PermissionClaimType
                    && string.Equals(claim.Value, requirement.Permission, StringComparison.Ordinal)))
            {
                context.Succeed(requirement);
                return;
            }
        }
    }
}
