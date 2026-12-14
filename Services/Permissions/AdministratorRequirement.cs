using DemoMVC.Models;
using DemoMVC.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;

namespace DemoMVC.Services.Permissions;

public sealed class AdministratorRequirement : IAuthorizationRequirement
{
}

public sealed class AdministratorAuthorizationHandler(
    UserManager<ApplicationUser> userManager)
    : AuthorizationHandler<AdministratorRequirement>
{
    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        AdministratorRequirement requirement)
    {
        var user = await userManager.GetUserAsync(context.User);
        if (user is not null
            && await userManager.IsInRoleAsync(user, IdentitySeeder.AdminRole))
        {
            context.Succeed(requirement);
        }
    }
}
