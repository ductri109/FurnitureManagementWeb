using FurnitureSalesSystemCustomerSite.Data;
using FurnitureShared.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FurnitureSalesSystem.Controllers
{
    public class ProductsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private const int PageSize = 6; // số sản phẩm mỗi trang

        public ProductsController(ApplicationDbContext context)
        {
            _context = context;
        }
        public IActionResult Category(int id)
        {
            var category = _context.Categories
                .Include(c => c.Products)
                .FirstOrDefault(c => c.Id == id);

            if (category == null)
                return NotFound();

            ViewBag.CategoryName = category.Name;

            var products = _context.Products
                .Include(p => p.Category) // Đảm bảo Category được load cho từng Product
                .Where(p => p.CategoryId == id)
                .ToList();

            return View(products);
        }
        public async Task<IActionResult> Index(string category, decimal? minPrice, decimal? maxPrice, int page = 1)
        {
            var query = _context.Products
                .Include(p => p.Category)
                .Where(p => p.Status) // chỉ hiển thị sản phẩm active
                .AsQueryable();

            // Lọc theo category
            if (!string.IsNullOrEmpty(category))
                query = query.Where(p => p.Category.Name == category);

            // Lọc theo price (Sử dụng FinalPrice để lọc theo giá thực tế)
            if (minPrice.HasValue)
                // ✅ Cải tiến: Lọc theo FinalPrice (Giá sau khuyến mãi)
                query = query.Where(p => p.SalePrice.HasValue && p.SalePrice.Value >= minPrice.Value || !p.SalePrice.HasValue && p.Price >= minPrice.Value);
            if (maxPrice.HasValue)
                // ✅ Cải tiến: Lọc theo FinalPrice (Giá sau khuyến mãi)
                query = query.Where(p => p.SalePrice.HasValue && p.SalePrice.Value <= maxPrice.Value || !p.SalePrice.HasValue && p.Price <= maxPrice.Value);

            var totalProducts = await query.CountAsync();
            var totalPages = (int)Math.Ceiling(totalProducts / (double)PageSize);

            var products = await query
                .OrderByDescending(p => p.CreatedAt)
                .Skip((page - 1) * PageSize)
                .Take(PageSize)
                .ToListAsync();

            // Lưu filter hiện tại để view hiển thị lại
            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = totalPages;
            ViewBag.Category = category;
            ViewBag.MinPrice = minPrice;
            ViewBag.MaxPrice = maxPrice;

            // Lấy danh sách category cho dropdown
            ViewBag.Categories = await _context.Categories
                .Select(c => c.Name)
                .ToListAsync();

            return View(products);
        }

        public async Task<IActionResult> Detail(int id)
        {
            var product = await _context.Products
                .Include(x => x.Category)
                .FirstOrDefaultAsync(x => x.Id == id && x.Status == true);

            if (product == null) return NotFound();

            return View(product);
        }
    }
}