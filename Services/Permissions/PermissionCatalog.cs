namespace DemoMVC.Services.Permissions;

public static class PermissionCatalog
{
    public static IReadOnlyList<PermissionDefinition> All { get; } =
    [
        new("Home", "Index", "Trang chủ"),
        new("Home", "Privacy", "Chính sách riêng tư"),
        new("RoutingDemo", "Index", "Xem route demo"),
        new("RoutingDemo", "Product", "Xem route sản phẩm demo"),
        new("RoutingDemo", "Search", "Tìm kiếm route demo"),
        new("SanPham", "Index", "Xem danh sách sản phẩm"),
        new("SanPham", "DanhSach", "Tải danh sách sản phẩm"),
        new("SanPham", "Details", "Xem chi tiết sản phẩm"),
        new("SanPham", "Create", "Thêm sản phẩm"),
        new("SanPham", "Edit", "Sửa sản phẩm"),
        new("SanPham", "Delete", "Xóa sản phẩm"),
        new("SinhVien", "Index", "Xem danh sách sinh viên"),
        new("SinhVien", "DanhSach", "Tải danh sách sinh viên"),
        new("SinhVien", "Details", "Xem chi tiết sinh viên"),
        new("SinhVien", "Create", "Thêm sinh viên"),
        new("SinhVien", "Edit", "Sửa sinh viên"),
        new("SinhVien", "Delete", "Xóa sinh viên")
    ];

    public static IReadOnlySet<string> Names { get; } =
        All.Select(permission => permission.Name).ToHashSet(StringComparer.Ordinal);

    public static IReadOnlyList<PermissionDefinition> DefaultUserPermissions { get; } =
        All.Where(permission =>
            permission.Controller == "Home"
            || (permission.Controller == "SanPham"
                && permission.Action is "Index" or "DanhSach" or "Details")
            || (permission.Controller == "SinhVien"
                && permission.Action is "Index" or "DanhSach" or "Details"))
        .ToArray();
}
