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

## Importing Excel data

The Admin navigation includes **Nhập Excel**. Download the workbook template
for the supported application tables: `Khoas`, `SanPhams`, `SinhViens`, and
`SinhVienCodeSequences`. Use the worksheet names and property names in the
first row exactly as shown; omit worksheets for tables that should not be
imported. Identity worksheets and unknown worksheets are rejected.

The importer accepts `.xlsx` files up to 10 MB and processes all supplied
worksheets in one database transaction. **Ghi bổ sung** inserts new rows and
aborts the complete upload if a primary key already exists. **Ghi đè bản ghi
trùng khóa** updates rows with matching primary keys and inserts unmatched
rows; existing database rows not present in the workbook remain unchanged.
The user must confirm the selected mode in the form and in a browser prompt.
For products, leave `Id` blank to add a product; provide an existing `Id` to
update it in overwrite mode. A failed import rolls back all sheets.
