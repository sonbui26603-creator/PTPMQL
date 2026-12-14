# Role and action permissions

The application stores action permissions as claims on Identity roles. No schema
migration is needed because Identity's `AspNetRoleClaims` table stores them.

## Administration

Sign in with an account assigned the `Admin` role to open **Quản lý role** and
**Gán role** from the navigation bar. Administrators can create, rename, and
delete custom roles, assign roles to users, and select the allowed controller
actions for each role. A role assigned to a user has no access to actions until
those permissions are granted.

The `Admin` role always bypasses action permission checks; its permissions
cannot be edited. The last Admin account and the signed-in Admin account are
protected from removal of the Admin role. Role changes and permission changes
are checked against Identity on requests, so they take effect without requiring
users to sign in again.

Newly registered accounts receive the `User` role. On application startup the
seeder grants that role the default read permissions for Home, Products, and
Students once. Administrators can change those permissions later.

## Adding an action

When adding an MVC action that needs configurable access:

1. Add its `Controller.Action` entry to `PermissionCatalog`.
2. Add a policy constant to `PermissionPolicies`.
3. Apply `[Authorize(Policy = PermissionPolicies.YourAction)]` to the action.
4. Update the relevant view to show links or controls only when
   `IAuthorizationService.AuthorizeAsync` succeeds.

Account registration, login, email confirmation, and password recovery remain
available without authentication. Role administration is restricted to the
current Admin role.
