using DemoMVC.Services;
using DemoMVC.Services.Permissions;
using DemoMVC.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DemoMVC.Controllers;

[Authorize(Policy = PermissionPolicies.AdminOnly)]
public sealed class ExcelImportController(
    ExcelImportService importService,
    ILogger<ExcelImportController> logger) : Controller
{
    [HttpGet]
    public IActionResult Index() => View(new ExcelImportViewModel());

    [HttpGet]
    public IActionResult Template()
    {
        var workbook = importService.CreateTemplate();
        return File(
            workbook,
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            "DemoMVC-import-template.xlsx");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(ExcelImportService.MaximumRequestSize)]
    public async Task<IActionResult> Upload(
        ExcelImportViewModel model,
        CancellationToken cancellationToken)
    {
        if (!model.Confirmed)
            ModelState.AddModelError(nameof(model.Confirmed), "Vui lòng xác nhận chế độ nhập dữ liệu trước khi tiếp tục.");

        if (!Enum.IsDefined(model.Mode))
            ModelState.AddModelError(nameof(model.Mode), "Chế độ nhập không hợp lệ.");

        if (model.File is { Length: > 0 } file)
        {
            if (!string.Equals(Path.GetExtension(file.FileName), ".xlsx", StringComparison.OrdinalIgnoreCase))
                ModelState.AddModelError(nameof(model.File), "Chỉ hỗ trợ file Excel .xlsx.");
            if (file.Length > ExcelImportService.MaxFileSize)
                ModelState.AddModelError(nameof(model.File), "Dung lượng file không được vượt quá 10 MB.");
        }

        if (!ModelState.IsValid || model.File is null)
            return View("Index", model);

        try
        {
            await using var stream = model.File.OpenReadStream();
            var result = await importService.ImportAsync(
                stream,
                model.File.Length,
                model.Mode,
                cancellationToken);

            model.ResultMessage =
                $"Hoàn tất: đã thêm {result.Inserted} và cập nhật {result.Updated} bản ghi. {string.Join("; ", result.TableSummaries)}.";
            ModelState.Clear();
            model.File = null;
            model.Confirmed = false;
            return View("Index", model);
        }
        catch (ExcelImportException exception)
        {
            ModelState.AddModelError(string.Empty, exception.Message);
            return View("Index", model);
        }
        catch (DbUpdateException exception)
        {
            logger.LogWarning(exception, "Không thể nhập workbook Excel do vi phạm ràng buộc dữ liệu.");
            ModelState.AddModelError(
                string.Empty,
                "Không thể lưu dữ liệu. Kiểm tra khóa ngoại, giá trị trùng hoặc các ràng buộc của bảng; toàn bộ lần nhập đã được hủy.");
            return View("Index", model);
        }
    }
}
