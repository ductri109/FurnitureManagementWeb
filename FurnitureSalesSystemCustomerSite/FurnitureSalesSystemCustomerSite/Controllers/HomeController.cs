using FurnitureSalesSystemCustomerSite.Data;
using FurnitureSalesSystemCustomerSite.Models.ViewModels;
using FurnitureShared.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;

namespace FurnitureSalesSystemCustomerSite.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly ApplicationDbContext _context;

        public HomeController(ILogger<HomeController> logger, ApplicationDbContext context)
        {
            _logger = logger;
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var categories = await _context.Products
                .Where(p => p.Status)
                .Include(p => p.Category)
                .GroupBy(p => p.Category)
                .Select(g => new CategoryCardViewModel
                {
                    Category = g.Key!,
                    FirstProduct = g.OrderBy(p => p.Id).FirstOrDefault()
                })
                .ToListAsync();

            return View(categories);
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }

        public IActionResult About()
        {
            return View();
        }

        public IActionResult Contact()
        {
            return View();
        }

        public IActionResult Collection(int? categoryId, int page = 1)
        {
            int pageSize = 6; // Số sản phẩm trên 1 trang

            // 1. Query Data
            var query = _context.Products.AsNoTracking().Where(p => p.Status == true); // Chỉ lấy sản phẩm đang hoạt động

            // 2. Lọc theo Category
            if (categoryId.HasValue)
            {
                query = query.Where(p => p.CategoryId == categoryId.Value);
            }

            // 3. Phân trang
            int totalItems = query.Count();
            int totalPages = (int)Math.Ceiling(totalItems / (double)pageSize);

            // 4. Lấy danh sách sản phẩm & Map sang ViewModel
            // Lưu ý: Không dùng thuộc tính [NotMapped] IsOnSale trong câu lệnh Select của LINQ to SQL
            var products = query
                .OrderByDescending(p => p.CreatedAt) // Mới nhất lên đầu
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(p => new ProductRender
                {
                    Id = p.Id,
                    Name = p.Name,
                    // Map từ p.Image sang ImageUrl, nếu null thì dùng ảnh placeholder
                    ImageUrl = !string.IsNullOrEmpty(p.Image) ? p.Image : "http://static.photos/indoor/640x360/1",
                    OriginalPrice = p.Price,
                    SalePrice = p.SalePrice,
                    SaleStartDate = p.SaleStartDate,
                    SaleEndDate = p.SaleEndDate
                })
                .ToList();

            // 5. Lấy danh mục & đếm số lượng
            var categories = _context.Categories.AsNoTracking()
                .Select(c => new CategoryRender
                {
                    Id = c.Id,
                    Name = c.Name,
                    ProductCount = c.Products.Count(p => p.Status == true)
                })
                .ToList();

            // 6. Trả về View
            var model = new ProductListViewModel
            {
                Products = products,
                Categories = categories,
                CurrentPage = page,
                TotalPages = totalPages,
                CurrentCategoryId = categoryId
            };

            return View(model);
        }
    }
}
