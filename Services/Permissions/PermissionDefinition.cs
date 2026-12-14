namespace DemoMVC.Services.Permissions;

public sealed record PermissionDefinition(string Controller, string Action, string DisplayName)
{
    public string Name => $"{Controller}.{Action}";
    public string Policy => $"{PermissionPolicyProvider.PolicyPrefix}{Name}";
}
