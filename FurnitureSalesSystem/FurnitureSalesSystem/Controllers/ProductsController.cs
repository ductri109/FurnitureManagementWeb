using FurnitureSalesSystem.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading.Tasks;
using X.PagedList;
using FurnitureShared.Models;
using FurnitureSalesSystem.Models.ViewModels;

namespace FurnitureSalesSystem.Controllers
{
    public class ProductsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ProductsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: Products
        [Authorize(Roles = "Giám đốc, Nhân viên kho, Nhân viên bán hàng")]
        public async Task<IActionResult> Index(int? page)
        {
            int pageNumber = page ?? 1;
            int pageSize = 10;

            var products = await _context.Products
                .Include(p => p.Category)
                .Where(p => p.Status)
                .OrderByDescending(p => p.UpdatedAt)
                .ToPagedListAsync(pageNumber, pageSize);

            ViewBag.CategoryId = _context.Categories
                .Select(c => new SelectListItem
                {
                    Value = c.Id.ToString(),
                    Text = c.Name
                }).ToList();

            return View(products);
        }


        // GET: Products/Details/5
        [Authorize(Roles = "Giám đốc, Nhân viên kho, Nhân viên bán hàng")]
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var product = await _context.Products
                .Include(p => p.Category)
                .FirstOrDefaultAsync(m => m.Id == id);
            if (product == null) return NotFound();

            return View(product);
        }

        // GET: Products/Create
        [Authorize(Roles = "Nhân viên kho")]
        public IActionResult Create()
        {
            ViewData["CategoryId"] = new SelectList(_context.Categories, "Id", "Name");
            return View(new ProductFormViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Nhân viên kho")]
        public async Task<IActionResult> Create(ProductFormViewModel model)
        {
            if (!ModelState.IsValid)
            {
                ViewData["CategoryId"] = new SelectList(_context.Categories, "Id", "Name", model.CategoryId);
                return View(model);
            }

            string? imagePath = null;

            // Xử lý file upload an toàn
            if (model.ImageFile != null && model.ImageFile.Length > 0)
            {
                try
                {
                    var folder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images", "products");
                    Directory.CreateDirectory(folder);
                    var fileName = Guid.NewGuid() + Path.GetExtension(model.ImageFile.FileName);
                    var fullPath = Path.Combine(folder, fileName);
                    using var stream = new FileStream(fullPath, FileMode.Create);
                    await model.ImageFile.CopyToAsync(stream);
                    imagePath = "/images/products/" + fileName;
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("ImageFile", "Lỗi khi upload ảnh: " + ex.Message);
                    ViewData["CategoryId"] = new SelectList(_context.Categories, "Id", "Name", model.CategoryId);
                    return View(model);
                }
            }

            // Tạo product mới từ ViewModel
            var product = new Product
            {
                Name = model.Name,
                Price = model.Price,
                Quantity = model.Quantity,
                CategoryId = model.CategoryId,
                Description = model.Description,
                Image = imagePath,
                CreatedAt = DateTime.Now,
                UpdatedAt = DateTime.Now,
                Status = true,
                // --- THÊM DÒNG NÀY ---
                SalePrice = model.SalePrice,
                SaleStartDate = model.SaleStartDate,
                SaleEndDate = model.SaleEndDate
            };
            Console.WriteLine(product.GetType().FullName); // Xem chắc chắn là FurnitureShared.Models.Product
            _context.Add(product);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                // Bắt lỗi DB
                ModelState.AddModelError("", "Lỗi khi lưu sản phẩm: " + ex.Message);
                ViewData["CategoryId"] = new SelectList(_context.Categories, "Id", "Name", model.CategoryId);
                return View(model);
            }

            return RedirectToAction(nameof(Index));
        }

        // GET: Products/Edit/5
        [Authorize(Roles = "Nhân viên kho")]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var product = await _context.Products.FindAsync(id);
            if (product == null) return NotFound();

            var vm = new ProductFormViewModel
            {
                Id = product.Id,
                Name = product.Name,
                Price = product.Price,
                Quantity = product.Quantity,
                CategoryId = product.CategoryId,
                Description = product.Description,
                ExistingImage = product.Image,
                // --- THÊM DÒNG NÀY ---
                SalePrice = product.SalePrice,
                SaleStartDate = product.SaleStartDate,
                SaleEndDate = product.SaleEndDate
            };

            ViewData["CategoryId"] = new SelectList(_context.Categories, "Id", "Name", product.CategoryId);
            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Nhân viên kho")]
        public async Task<IActionResult> Edit(ProductFormViewModel model)
        {
            if (!ModelState.IsValid)
            {
                ViewData["CategoryId"] = new SelectList(_context.Categories, "Id", "Name", model.CategoryId);
                return View(model);
            }

            var existingProduct = await _context.Products.FindAsync(model.Id);
            if (existingProduct == null) return NotFound();

            // Cập nhật các trường được phép sửa
            existingProduct.Name = model.Name;
            existingProduct.Price = model.Price;
            existingProduct.Quantity = model.Quantity;
            existingProduct.CategoryId = model.CategoryId;
            existingProduct.Description = model.Description;
            existingProduct.UpdatedAt = DateTime.Now;
            // --- THÊM DÒNG NÀY ---
            existingProduct.SalePrice = model.SalePrice;
            existingProduct.SaleStartDate = model.SaleStartDate;
            existingProduct.SaleEndDate = model.SaleEndDate;

            // Nếu upload ảnh mới
            if (model.ImageFile != null && model.ImageFile.Length > 0)
            {
                var imageFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images", "products");
                Directory.CreateDirectory(imageFolder);

                var fileName = Guid.NewGuid().ToString() + Path.GetExtension(model.ImageFile.FileName);
                var filePath = Path.Combine(imageFolder, fileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await model.ImageFile.CopyToAsync(stream);
                }

                existingProduct.Image = "/images/products/" + fileName;
            }

            _context.Update(existingProduct);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }


        // GET: Products/Delete/5
        [Authorize(Roles = "Nhân viên kho")]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();

            var product = await _context.Products
                .Include(p => p.Category)
                .FirstOrDefaultAsync(m => m.Id == id);
            if (product == null) return NotFound();

            return View(product);
        }

        // POST: Products/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Nhân viên kho")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var product = await _context.Products.FindAsync(id);
            if (product != null)
            {
                product.Status = false; // ❌ không xóa khỏi DB
                product.UpdatedAt = DateTime.Now;
                _context.Products.Update(product);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }


        // GET: Products/Overview
        [Authorize(Roles = "Giám đốc, Nhân viên kho, Nhân viên bán hàng")]
        public async Task<IActionResult> Overview()
        {
            var categories = await _context.Categories
                .Include(c => c.Products)
                .ToListAsync();

            var viewModel = categories.Select(c => new CategoryWithProductsViewModel
            {
                CategoryName = c.Name,
                Products = c.Products.ToList()
            }).ToList();

            return View(viewModel);
        }

        private bool ProductExists(int id)
        {
            return _context.Products.Any(e => e.Id == id);
        }
    }
}
