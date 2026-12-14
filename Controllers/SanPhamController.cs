
using DemoMVC.Data;
using DemoMVC.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DemoMVC.Controllers
{
    public class SanPhamController : Controller
    {
        private readonly AppDbContext _context;

        public SanPhamController(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var sanPhams = await GetSanPhamsAsync();
            return View(sanPhams);
        }

        [HttpGet]
        public async Task<IActionResult> DanhSach()
        {
            var sanPhams = await GetSanPhamsAsync();
            return PartialView("_DanhSach", sanPhams);
        }

        private Task<List<SanPham>> GetSanPhamsAsync()
        {
            return _context.SanPhams
                .AsNoTracking()
                .OrderBy(sanPham => sanPham.Id)
                .ToListAsync();
        }

        [HttpGet]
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
        public IActionResult Create()
        {
            return PartialView(new SanPham());
        }

        [HttpPost]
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
