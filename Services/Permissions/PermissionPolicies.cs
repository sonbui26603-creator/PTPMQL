namespace DemoMVC.Services.Permissions;

public static class PermissionPolicies
{
    public const string AdminOnly = "CurrentAdmin";
    public const string HomeIndex = "Permission:Home.Index";
    public const string HomePrivacy = "Permission:Home.Privacy";
    public const string RoutingDemoIndex = "Permission:RoutingDemo.Index";
    public const string RoutingDemoProduct = "Permission:RoutingDemo.Product";
    public const string RoutingDemoSearch = "Permission:RoutingDemo.Search";
    public const string SanPhamIndex = "Permission:SanPham.Index";
    public const string SanPhamDanhSach = "Permission:SanPham.DanhSach";
    public const string SanPhamDetails = "Permission:SanPham.Details";
    public const string SanPhamCreate = "Permission:SanPham.Create";
    public const string SanPhamEdit = "Permission:SanPham.Edit";
    public const string SanPhamDelete = "Permission:SanPham.Delete";
    public const string SinhVienIndex = "Permission:SinhVien.Index";
    public const string SinhVienDanhSach = "Permission:SinhVien.DanhSach";
    public const string SinhVienDetails = "Permission:SinhVien.Details";
    public const string SinhVienCreate = "Permission:SinhVien.Create";
    public const string SinhVienEdit = "Permission:SinhVien.Edit";
    public const string SinhVienDelete = "Permission:SinhVien.Delete";
}
