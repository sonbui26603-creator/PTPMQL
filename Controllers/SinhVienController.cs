using DemoMVC.Data;
using DemoMVC.Models;
using DemoMVC.Services;
using DemoMVC.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using DemoMVC.Services.Permissions;

namespace DemoMVC.Controllers;

[Authorize]
public class SinhVienController(AppDbContext context, SinhVienCodeGenerator codeGenerator) : Controller
{
    private const int PageSize = 10;

    [Authorize(Policy = PermissionPolicies.SinhVienIndex)]
    public async Task<IActionResult> Index(
        string? q,
        int page = 1,
        CancellationToken cancellationToken = default)
    {
        var sinhViens = await GetSinhViensAsync(q, page, cancellationToken);
        return View(sinhViens);
    }

    [HttpGet]
    [Authorize(Policy = PermissionPolicies.SinhVienDanhSach)]
    public async Task<IActionResult> DanhSach(
        string? q,
        int page = 1,
        CancellationToken cancellationToken = default)
    {
        return PartialView("_DanhSach", await GetSinhViensAsync(q, page, cancellationToken));
    }

    private async Task<PagedResult<SinhVien>> GetSinhViensAsync(
        string? q,
        int page,
        CancellationToken cancellationToken)
    {
        var searchTerm = q?.Trim() ?? string.Empty;
        IQueryable<SinhVien> query = context.SinhViens
            .AsNoTracking()
            .Include(sinhVien => sinhVien.Khoa);

        if (searchTerm.Length > 0)
        {
            query = query.Where(sinhVien =>
                sinhVien.MaSinhVien.Contains(searchTerm)
                || sinhVien.HoTen.Contains(searchTerm)
                || sinhVien.MaKhoa.Contains(searchTerm)
                || sinhVien.Khoa.TenKhoa.Contains(searchTerm));
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)PageSize));
        page = Math.Clamp(page, 1, totalPages);

        var items = await query
            .OrderBy(sinhVien => sinhVien.MaSinhVien)
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<SinhVien>
        {
            Items = items,
            SearchTerm = searchTerm,
            PageIndex = page,
            PageSize = PageSize,
            TotalCount = totalCount
        };
    }

    [Authorize(Policy = PermissionPolicies.SinhVienDetails)]
    public async Task<IActionResult> Details(string? id, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(id))
            return NotFound();

        var sinhVien = await context.SinhViens
            .AsNoTracking()
            .Include(item => item.Khoa)
            .SingleOrDefaultAsync(item => item.MaSinhVien == id, cancellationToken);

        return sinhVien is null ? NotFound() : PartialView("_DetailsModal", sinhVien);
    }

    [HttpGet]
    [Authorize(Policy = PermissionPolicies.SinhVienCreate)]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        var viewModel = new SinhVienCreateViewModel();
        await PopulateKhoaOptionsAsync(viewModel, cancellationToken);
        return PartialView("_CreateModal", viewModel);
    }

    [HttpPost]
    [Authorize(Policy = PermissionPolicies.SinhVienCreate)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        SinhVienCreateViewModel viewModel,
        CancellationToken cancellationToken)
    {
        if (ModelState.IsValid
            && !await context.Khoas.AnyAsync(khoa => khoa.MaKhoa == viewModel.MaKhoa, cancellationToken))
        {
            ModelState.AddModelError(nameof(viewModel.MaKhoa), "Khoa được chọn không tồn tại.");
        }

        if (!ModelState.IsValid)
        {
            await PopulateKhoaOptionsAsync(viewModel, cancellationToken);
            Response.StatusCode = StatusCodes.Status422UnprocessableEntity;
            return PartialView("_CreateModal", viewModel);
        }

        var sinhVien = new SinhVien
        {
            HoTen = viewModel.HoTen.Trim(),
            NamNhapHoc = viewModel.NamNhapHoc,
            MaHeDaoTao = viewModel.MaHeDaoTao,
            MaNganh = viewModel.MaNganh,
            MaKhoa = viewModel.MaKhoa
        };

        try
        {
            await codeGenerator.CreateAsync(sinhVien, cancellationToken);
        }
        catch (SinhVienCodeSequenceExhaustedException exception)
        {
            ModelState.AddModelError(string.Empty, exception.Message);
            await PopulateKhoaOptionsAsync(viewModel, cancellationToken);
            Response.StatusCode = StatusCodes.Status422UnprocessableEntity;
            return PartialView("_CreateModal", viewModel);
        }
        catch (TimeoutException exception)
        {
            ModelState.AddModelError(string.Empty, exception.Message);
            await PopulateKhoaOptionsAsync(viewModel, cancellationToken);
            Response.StatusCode = StatusCodes.Status422UnprocessableEntity;
            return PartialView("_CreateModal", viewModel);
        }

        return NoContent();
    }

    [HttpGet]
    [Authorize(Policy = PermissionPolicies.SinhVienEdit)]
    public async Task<IActionResult> Edit(string? id, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(id))
            return NotFound();

        var sinhVien = await context.SinhViens
            .AsNoTracking()
            .SingleOrDefaultAsync(item => item.MaSinhVien == id, cancellationToken);

        if (sinhVien is null)
            return NotFound();

        var viewModel = new SinhVienEditViewModel
        {
            MaSinhVien = sinhVien.MaSinhVien,
            HoTen = sinhVien.HoTen,
            MaKhoa = sinhVien.MaKhoa
        };
        await PopulateKhoaOptionsAsync(viewModel, cancellationToken);
        return PartialView("_EditModal", viewModel);
    }

    [HttpPost]
    [Authorize(Policy = PermissionPolicies.SinhVienEdit)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        string id,
        SinhVienEditViewModel viewModel,
        CancellationToken cancellationToken)
    {
        if (id != viewModel.MaSinhVien)
            return NotFound();

        if (ModelState.IsValid
            && !await context.Khoas.AnyAsync(khoa => khoa.MaKhoa == viewModel.MaKhoa, cancellationToken))
        {
            ModelState.AddModelError(nameof(viewModel.MaKhoa), "Khoa được chọn không tồn tại.");
        }

        var sinhVien = await context.SinhViens
            .SingleOrDefaultAsync(item => item.MaSinhVien == id, cancellationToken);

        if (sinhVien is null)
            return NotFound();

        if (!ModelState.IsValid)
        {
            await PopulateKhoaOptionsAsync(viewModel, cancellationToken);
            Response.StatusCode = StatusCodes.Status422UnprocessableEntity;
            return PartialView("_EditModal", viewModel);
        }

        sinhVien.HoTen = viewModel.HoTen.Trim();
        sinhVien.MaKhoa = viewModel.MaKhoa;
        await context.SaveChangesAsync(cancellationToken);

        return NoContent();
    }

    [HttpGet]
    [Authorize(Policy = PermissionPolicies.SinhVienDelete)]
    public async Task<IActionResult> Delete(string? id, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(id))
            return NotFound();

        var sinhVien = await context.SinhViens
            .AsNoTracking()
            .Include(item => item.Khoa)
            .SingleOrDefaultAsync(item => item.MaSinhVien == id, cancellationToken);

        return sinhVien is null ? NotFound() : PartialView("_DeleteModal", sinhVien);
    }

    [HttpPost, ActionName("Delete")]
    [Authorize(Policy = PermissionPolicies.SinhVienDelete)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(string id, CancellationToken cancellationToken)
    {
        var sinhVien = await context.SinhViens.FindAsync([id], cancellationToken);

        if (sinhVien is null)
            return NotFound();

        context.SinhViens.Remove(sinhVien);
        await context.SaveChangesAsync(cancellationToken);

        return NoContent();
    }

    private async Task PopulateKhoaOptionsAsync(
        SinhVienCreateViewModel viewModel,
        CancellationToken cancellationToken)
    {
        viewModel.DanhSachKhoa = await GetKhoaOptionsAsync(viewModel.MaKhoa, cancellationToken);
    }

    private async Task PopulateKhoaOptionsAsync(
        SinhVienEditViewModel viewModel,
        CancellationToken cancellationToken)
    {
        viewModel.DanhSachKhoa = await GetKhoaOptionsAsync(viewModel.MaKhoa, cancellationToken);
    }

    private async Task<List<SelectListItem>> GetKhoaOptionsAsync(
        string selectedMaKhoa,
        CancellationToken cancellationToken)
    {
        return await context.Khoas
            .AsNoTracking()
            .OrderBy(khoa => khoa.TenKhoa)
            .Select(khoa => new SelectListItem
            {
                Value = khoa.MaKhoa,
                Text = $"{khoa.TenKhoa} ({khoa.MaKhoa})",
                Selected = khoa.MaKhoa == selectedMaKhoa
            })
            .ToListAsync(cancellationToken);
    }
}
