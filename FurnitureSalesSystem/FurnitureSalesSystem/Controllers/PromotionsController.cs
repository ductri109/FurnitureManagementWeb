using FurnitureSalesSystem.Data;
using FurnitureSalesSystem.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace FurnitureSalesSystem.Controllers
{
    [Authorize(Roles = "Giám đốc, Nhân viên kho")] // Chỉ quản lý mới được chạy KM
    public class PromotionsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public PromotionsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: Trang tạo chiến dịch
        public IActionResult Create()
        {
            ViewBag.Categories = new SelectList(_context.Categories, "Id", "Name");
            return View();
        }

        // POST: Áp dụng khuyến mãi
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Apply(PromotionCampaignViewModel model)
        {
            if (model.StartDate >= model.EndDate)
            {
                ModelState.AddModelError("", "Ngày kết thúc phải sau ngày bắt đầu.");
            }

            if (ModelState.IsValid)
            {
                // 1. Lọc sản phẩm theo danh mục (hoặc lấy hết nếu không chọn)
                var query = _context.Products.AsQueryable();

                if (model.TargetCategoryId.HasValue)
                {
                    query = query.Where(p => p.CategoryId == model.TargetCategoryId.Value);
                }

                var products = await query.ToListAsync();
                int count = 0;

                // 2. Duyệt qua từng sản phẩm và tính giá Sale
                foreach (var p in products)
                {
                    // Tính giá giảm: Giá gốc - (Giá gốc * % / 100)
                    decimal discountAmount = p.Price * model.DiscountPercentage / 100;
                    decimal newSalePrice = p.Price - discountAmount;

                    // Làm tròn số (VD: 95543 -> 95000 hoặc 96000 cho đẹp)
                    // Ở đây mình làm tròn đến hàng nghìn
                    newSalePrice = Math.Round(newSalePrice / 1000) * 1000;

                    // Cập nhật vào DB
                    p.SalePrice = newSalePrice;
                    p.SaleStartDate = model.StartDate;
                    p.SaleEndDate = model.EndDate;
                    p.UpdatedAt = DateTime.Now;

                    count++;
                }

                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = $"Đã áp dụng khuyến mãi '{model.CampaignName}' cho {count} sản phẩm!";
                return RedirectToAction("Index", "Products");
            }

            ViewBag.Categories = new SelectList(_context.Categories, "Id", "Name");
            return View("Create", model);
        }

        // POST: Xóa khuyến mãi (Reset về giá gốc)
        [HttpPost]
        public async Task<IActionResult> ClearPromotions(int? categoryId)
        {
            var query = _context.Products.Where(p => p.SalePrice != null);

            if (categoryId.HasValue)
            {
                query = query.Where(p => p.CategoryId == categoryId.Value);
            }

            var products = await query.ToListAsync();

            foreach (var p in products)
            {
                p.SalePrice = null;
                p.SaleStartDate = null;
                p.SaleEndDate = null;
            }

            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = $"Đã gỡ bỏ khuyến mãi cho {products.Count} sản phẩm.";
            return RedirectToAction("Index", "Products");
        }
    }
}