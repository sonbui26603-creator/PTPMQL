
using DemoMVC.Data;
using DemoMVC.Models;
using DemoMVC.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using DemoMVC.Services.Permissions;

namespace DemoMVC.Controllers
{
    [Authorize]
    public class SanPhamController : Controller
    {
        private const int PageSize = 10;
        private readonly AppDbContext _context;

        public SanPhamController(AppDbContext context)
        {
            _context = context;
        }

        [Authorize(Policy = PermissionPolicies.SanPhamIndex)]
        public async Task<IActionResult> Index(string? q, int page = 1)
        {
            var sanPhams = await GetSanPhamsAsync(q, page);
            return View(sanPhams);
        }

        [HttpGet]
        [Authorize(Policy = PermissionPolicies.SanPhamDanhSach)]
        public async Task<IActionResult> DanhSach(string? q, int page = 1)
        {
            var sanPhams = await GetSanPhamsAsync(q, page);
            return PartialView("_DanhSach", sanPhams);
        }

        private async Task<PagedResult<SanPham>> GetSanPhamsAsync(string? q, int page)
        {
            var searchTerm = q?.Trim() ?? string.Empty;
            var query = _context.SanPhams.AsNoTracking();

            if (searchTerm.Length > 0)
                query = query.Where(sanPham => sanPham.TenSanPham.Contains(searchTerm));

            var totalCount = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)PageSize));
            page = Math.Clamp(page, 1, totalPages);

            var items = await query
                .OrderBy(sanPham => sanPham.Id)
                .Skip((page - 1) * PageSize)
                .Take(PageSize)
                .ToListAsync();

            return new PagedResult<SanPham>
            {
                Items = items,
                SearchTerm = searchTerm,
                PageIndex = page,
                PageSize = PageSize,
                TotalCount = totalCount
            };
        }

        [HttpGet]
        [Authorize(Policy = PermissionPolicies.SanPhamDetails)]
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
                return NotFound();

            var sanPham = await _context.SanPhams
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == id);

            if (sanPham == null)
                return NotFound();

            return PartialView(sanPham);
        }

        [HttpGet]
        [Authorize(Policy = PermissionPolicies.SanPhamCreate)]
        public IActionResult Create()
        {
            return PartialView(new SanPham());
        }

        [HttpPost]
        [Authorize(Policy = PermissionPolicies.SanPhamCreate)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(SanPham sanPham)
        {
            if (!ModelState.IsValid)
            {
                Response.StatusCode = StatusCodes.Status422UnprocessableEntity;
                return PartialView(sanPham);
            }

            _context.SanPhams.Add(sanPham);
            await _context.SaveChangesAsync();

            return NoContent();
        }

        [HttpGet]
        [Authorize(Policy = PermissionPolicies.SanPhamEdit)]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
                return NotFound();

            var sanPham = await _context.SanPhams.FindAsync(id);

            if (sanPham == null)
                return NotFound();

            return PartialView(sanPham);
        }

        [HttpPost]
        [Authorize(Policy = PermissionPolicies.SanPhamEdit)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, SanPham sanPham)
        {
            if (id != sanPham.Id)
                return NotFound();

            var sanPhamCanSua = await _context.SanPhams.FindAsync(id);
            if (sanPhamCanSua == null)
                return NotFound();

            if (!ModelState.IsValid)
            {
                Response.StatusCode = StatusCodes.Status422UnprocessableEntity;
                return PartialView(sanPham);
            }

            sanPhamCanSua.TenSanPham = sanPham.TenSanPham.Trim();
            sanPhamCanSua.Gia = sanPham.Gia;
            sanPhamCanSua.SoLuong = sanPham.SoLuong;
            await _context.SaveChangesAsync();

            return NoContent();
        }

        [HttpGet]
        [Authorize(Policy = PermissionPolicies.SanPhamDelete)]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
                return NotFound();

            var sanPham = await _context.SanPhams
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == id);

            if (sanPham == null)
                return NotFound();

            return PartialView(sanPham);
        }

        [HttpPost, ActionName("Delete")]
        [Authorize(Policy = PermissionPolicies.SanPhamDelete)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var sanPham = await _context.SanPhams.FindAsync(id);

            if (sanPham == null)
                return NotFound();

            _context.SanPhams.Remove(sanPham);
            await _context.SaveChangesAsync();

            return NoContent();
        }
    }
}
