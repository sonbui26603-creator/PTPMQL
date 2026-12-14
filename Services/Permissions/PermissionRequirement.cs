using Microsoft.AspNetCore.Authorization;

namespace DemoMVC.Services.Permissions;

public sealed record PermissionRequirement(string Permission) : IAuthorizationRequirement;
