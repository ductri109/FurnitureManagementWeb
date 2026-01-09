using FurnitureSalesSystem.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using X.PagedList;
using FurnitureShared.Models;
using FurnitureSalesSystem.Models.ViewModels;
using System.Data;
using BCrypt.Net;

namespace FurnitureSalesSystem.Controllers
{
    public class OrdersController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;

        public OrdersController(ApplicationDbContext context, UserManager<IdentityUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // 🚀 HÀM HỖ TRỢ: TÍNH TỔNG CHI TIÊU VÀ CẬP NHẬT CẤP ĐỘ THÀNH VIÊN
        private async Task UpdateCustomerTotalSpentAndTier(int customerId)
        {
            var customer = await _context.Customers.FindAsync(customerId);
            if (customer == null) return;

            // Tính toán lại TotalSpent từ các đơn hàng KHÔNG bị HỦY 
            decimal totalSpent = await _context.Orders
                .Where(o => o.CustomerId == customerId && o.Status != OrderStatus.Cancelled)
                .SumAsync(o => o.TotalAmount);

            customer.TotalSpent = totalSpent;

            // 2. Cập nhật cấp độ thành viên dựa trên TotalSpent (sử dụng logic trong Model)
            customer.UpdateTierBasedOnSpent();

            // Không gọi SaveChanges ở đây.
        }

        // GET: Orders/Create
        [Authorize(Roles = "Nhân viên bán hàng")]
        public async Task<IActionResult> Create()
        {
            var customers = await _context.Customers.ToListAsync();
            var products = await _context.Products
                .Where(p => p.Status)
                .ToListAsync();

            ViewBag.CustomerList = new SelectList(customers, "Id", "FullName");
            ViewBag.Products = products;
            ViewBag.Customers = customers;

            var vm = new OrderCreateViewModel
            {
                Customers = customers,
                Products = products,
                OrderDate = DateTime.Now,
                CreatedBy = User.Identity?.Name ?? "Không xác định"
            };

            return View(vm);
        }

        // POST: Orders/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Nhân viên bán hàng")]
        public async Task<IActionResult> Create(OrderCreateViewModel vm)
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId) || !_context.Users.Any(u => u.Id == userId))
            {
                ModelState.AddModelError("", "Tài khoản hiện tại không hợp lệ.");
                await LoadViewData(vm);
                return View(vm);
            }

            if (!ModelState.IsValid || vm.Items == null || !vm.Items.Any())
            {
                ModelState.AddModelError("", "Vui lòng chọn ít nhất một sản phẩm.");
                await LoadViewData(vm);
                return View(vm);
            }

            int customerId;
            Customer? customer = null;

            if (vm.CustomerId == 0 || vm.CustomerId == null)
            {
                // ... (Logic Tạo Khách hàng Mới) ...
                if (string.IsNullOrWhiteSpace(vm.CustomerName) || string.IsNullOrWhiteSpace(vm.CustomerPhone))
                {
                    ModelState.AddModelError("", "Vui lòng chọn khách hàng có sẵn hoặc nhập đầy đủ Tên và Số điện thoại để tạo khách hàng mới.");
                    await LoadViewData(vm);
                    return View(vm);
                }

                var fullNameParts = vm.CustomerName.Trim().Split(' ');
                var lastName = fullNameParts.LastOrDefault() ?? "customer";
                string rawPassword = $"{lastName.ToLower()}123@";
                string passwordHash = BCrypt.Net.BCrypt.HashPassword(rawPassword);
                string uniqueSuffix = Guid.NewGuid().ToString().Substring(0, 4);
                string username = $"{lastName.ToLower()}_{uniqueSuffix}";

                customer = new Customer
                {
                    FullName = vm.CustomerName.Trim(),
                    Phone = vm.CustomerPhone.Trim(),
                    Address = vm.CustomerAddress?.Trim(),
                    Username = username,
                    PasswordHash = passwordHash,
                    TotalSpent = 0m,
                    Tier = MembershipTier.Standard,
                    CreatedDate = DateTime.Now
                };

                _context.Customers.Add(customer);
                await _context.SaveChangesAsync();

                customerId = customer.Id;
                TempData["SuccessMessage"] = $"Đã tạo khách hàng mới: {customer.FullName} và Đơn hàng.";
            }
            else
            {
                customerId = vm.CustomerId;
                customer = await _context.Customers.FindAsync(customerId);

                if (customer == null)
                {
                    ModelState.AddModelError("", "Khách hàng được chọn không tồn tại.");
                    await LoadViewData(vm);
                    return View(vm);
                }
            }

            // Lấy chiết khấu thành viên hiện tại của khách hàng
            decimal customerDiscountRate = customer?.GetDiscountPercentage() ?? 0m;
            decimal subTotal = 0m;

            var order = new Order
            {
                CustomerId = customerId,
                OrderDate = DateTime.Now,
                UserId = userId,
                Status = vm.Status,
                InternalNote = vm.InternalNote,
                CustomerNote = vm.CustomerNote,
                OrderDetails = new List<OrderDetail>(),
                TotalAmount = 0
            };

            foreach (var item in vm.Items)
            {
                var product = await _context.Products.FindAsync(item.ProductId);

                if (product == null)
                {
                    ModelState.AddModelError("", $"Sản phẩm ID {item.ProductId} không tồn tại.");
                    await LoadViewData(vm);
                    return View(vm);
                }

                if (product.Quantity < item.Quantity)
                {
                    ModelState.AddModelError("", $"Sản phẩm '{product.Name}' chỉ còn {product.Quantity} trong kho.");
                    await LoadViewData(vm);
                    return View(vm);
                }

                decimal actualPrice = product.FinalPrice;

                order.OrderDetails.Add(new OrderDetail
                {
                    ProductId = item.ProductId,
                    Quantity = item.Quantity,
                    UnitPrice = actualPrice
                });

                subTotal += (actualPrice * item.Quantity);
                product.Quantity -= item.Quantity;
            }

            // TÍNH TOÁN TOTAL AMOUNT SAU KHI ÁP DỤNG CHIẾT KHẤU
            decimal discountAmount = subTotal * customerDiscountRate;
            order.TotalAmount = subTotal - discountAmount;

            _context.Orders.Add(order);

            // Lưu Order và các thay đổi tồn kho/khách hàng (nếu tạo mới)
            await _context.SaveChangesAsync();

            // 🚀 CẬP NHẬT TotalSpent VÀ TIER SAU KHI TẠO ĐƠN HÀNG MỚI
            await UpdateCustomerTotalSpentAndTier(customerId);

            // Lưu cập nhật TotalSpent và Tier
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        // ✅ Hàm riêng để nạp lại dữ liệu cho View khi có lỗi
        private async Task LoadViewData(OrderCreateViewModel vm)
        {
            var customers = await _context.Customers.ToListAsync();
            var products = await _context.Products
                .Include(p => p.Category)
                .Where(p => p.Status)
                .ToListAsync();

            ViewBag.CustomerList = new SelectList(customers, "Id", "FullName", vm.CustomerId);
            ViewBag.Products = products;
            ViewBag.Customers = customers;

            vm.Customers = customers;
            vm.Products = products;
        }

        [Authorize(Roles = "Giám đốc, Nhân viên bán hàng")]
        public async Task<IActionResult> Index(string? statusFilter, string? customerName, int? page)
        {
            int pageSize = 10;
            int pageNumber = page ?? 1;

            var ordersQuery = _context.Orders
                .Include(o => o.Customer)
                .Include(o => o.OrderDetails)
                .ThenInclude(od => od.Product)
                .AsQueryable();

            if (!string.IsNullOrEmpty(statusFilter) && Enum.TryParse<OrderStatus>(statusFilter, out var parsedStatus))
            {
                ordersQuery = ordersQuery.Where(o => o.Status == parsedStatus);
            }

            if (!string.IsNullOrEmpty(customerName))
            {
                ordersQuery = ordersQuery.Where(o => o.Customer != null && o.Customer.FullName.Contains(customerName));
            }

            var pagedOrders = await ordersQuery
                .OrderByDescending(o => o.OrderDate)
                .ToPagedListAsync(pageNumber, pageSize);

            var userIds = pagedOrders.Select(o => o.UserId).Where(id => !string.IsNullOrEmpty(id)).Distinct().ToList();
            var users = await _userManager.Users
                .Where(u => userIds.Contains(u.Id))
                .ToListAsync();

            ViewBag.UserNames = pagedOrders.ToDictionary(
                o => o.Id,
                o => o.UserId != null ? users.FirstOrDefault(u => u.Id == o.UserId)?.UserName ?? "Không xác định" : "Không xác định"
            );

            ViewBag.StatusList = Enum.GetValues(typeof(OrderStatus))
                .Cast<OrderStatus>()
                .Select(s => new SelectListItem
                {
                    Value = s.ToString(),
                    Text = s.ToString(),
                    Selected = (statusFilter == s.ToString())
                }).ToList();

            ViewBag.CurrentStatus = statusFilter;
            ViewBag.CurrentCustomer = customerName;

            return View(pagedOrders);
        }

        [Authorize(Roles = "Giám đốc, Nhân viên bán hàng")]
        public async Task<IActionResult> Details(int id)
        {
            var order = await _context.Orders
                .Include(o => o.Customer)
                .Include(o => o.OrderDetails).ThenInclude(od => od.Product)
                .FirstOrDefaultAsync(o => o.Id == id);

            if (order == null) return NotFound();

            return View(order);
        }

        [Authorize(Roles = "Nhân viên bán hàng")]
        public async Task<IActionResult> Edit(int id)
        {
            var order = await _context.Orders
               .Include(o => o.Customer)
               .Include(o => o.OrderDetails)
               .FirstOrDefaultAsync(o => o.Id == id);

            if (order == null)
            {
                return NotFound();
            }

            var viewModel = new OrderCreateViewModel
            {
                OrderId = order.Id,
                CustomerId = order.CustomerId,
                CustomerName = order.Customer?.FullName,
                CustomerPhone = order.Customer?.Phone,
                CustomerAddress = order.Customer?.Address,
                Status = order.Status,
                Items = order.OrderDetails.Select(od => new OrderItemViewModel
                {
                    ProductId = od.ProductId,
                    Quantity = od.Quantity,
                    UnitPrice = od.UnitPrice
                }).ToList(),
                InternalNote = order.InternalNote,
                CustomerNote = order.CustomerNote,

                Products = await _context.Products.Where(p => p.Status).ToListAsync(),
                Customers = await _context.Customers.ToListAsync()
            };

            ViewBag.CustomerList = new SelectList(viewModel.Customers, "Id", "FullName", viewModel.CustomerId);
            ViewBag.Products = viewModel.Products;
            ViewBag.Customers = viewModel.Customers;

            return View("Create", viewModel);
        }


        // POST: Orders/Edit
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Nhân viên bán hàng")]
        public async Task<IActionResult> Edit(int id, OrderCreateViewModel vm)
        {
            var order = await _context.Orders
                .Include(o => o.OrderDetails)
                .FirstOrDefaultAsync(o => o.Id == id);

            if (order == null) return NotFound();

            if (!ModelState.IsValid || vm.Items == null || !vm.Items.Any())
            {
                await LoadViewData(vm);
                ModelState.AddModelError("", "Vui lòng chọn ít nhất một sản phẩm.");
                return View("Create", vm);
            }

            int oldCustomerId = order.CustomerId;

            // 1. Hoàn trả lại số lượng sản phẩm cũ vào kho
            foreach (var od in order.OrderDetails)
            {
                var product = await _context.Products.FindAsync(od.ProductId);
                if (product != null)
                {
                    product.Quantity += od.Quantity;
                }
            }

            // 2. Xoá chi tiết cũ
            _context.OrderDetails.RemoveRange(order.OrderDetails);

            // 3. Lấy thông tin khách hàng hiện tại để tính chiết khấu
            var customer = await _context.Customers.FindAsync(vm.CustomerId);
            if (customer == null)
            {
                await LoadViewData(vm);
                ModelState.AddModelError("", "Khách hàng được chọn không tồn tại.");
                return View("Create", vm);
            }

            decimal customerDiscountRate = customer.GetDiscountPercentage();

            // 4. Cập nhật thông tin chung
            order.CustomerId = vm.CustomerId;
            order.Status = vm.Status;
            order.InternalNote = vm.InternalNote;
            order.CustomerNote = vm.CustomerNote;

            order.OrderDetails = new List<OrderDetail>();
            decimal subTotal = 0m;

            // 5. Tạo chi tiết mới và trừ kho
            foreach (var item in vm.Items)
            {
                var product = await _context.Products.FindAsync(item.ProductId);

                if (product == null)
                {
                    ModelState.AddModelError("", $"Sản phẩm ID {item.ProductId} không tồn tại.");
                    await LoadViewData(vm);
                    return View("Create", vm);
                }

                if (product.Quantity < item.Quantity)
                {
                    ModelState.AddModelError("", $"Sản phẩm '{product.Name}' chỉ còn {product.Quantity} trong kho.");
                    await LoadViewData(vm);
                    return View("Create", vm);
                }

                decimal actualPrice = product.FinalPrice;

                order.OrderDetails.Add(new OrderDetail
                {
                    ProductId = item.ProductId,
                    Quantity = item.Quantity,
                    UnitPrice = actualPrice
                });

                subTotal += (actualPrice * item.Quantity);
                product.Quantity -= item.Quantity;
            }

            // 6. Tính toán TotalAmount mới
            decimal newDiscountAmount = subTotal * customerDiscountRate;
            order.TotalAmount = subTotal - newDiscountAmount;

            await _context.SaveChangesAsync();

            // 🚀 CẬP NHẬT TotalSpent VÀ TIER cho KHÁCH HÀNG MỚI
            await UpdateCustomerTotalSpentAndTier(customer.Id);

            // Nếu khách hàng thay đổi, cập nhật cho khách hàng cũ
            if (oldCustomerId != vm.CustomerId)
            {
                await UpdateCustomerTotalSpentAndTier(oldCustomerId);
            }

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        // POST: Orders/Delete
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Nhân viên bán hàng")]
        public async Task<IActionResult> Delete(int id)
        {
            var order = await _context.Orders
                .Include(o => o.OrderDetails)
                .FirstOrDefaultAsync(o => o.Id == id);

            if (order == null) return NotFound();

            int customerId = order.CustomerId;

            if (order.Status != OrderStatus.Cancelled)
            {
                foreach (var od in order.OrderDetails!)
                {
                    var product = await _context.Products.FindAsync(od.ProductId);
                    if (product != null)
                    {
                        product.Quantity += od.Quantity;
                    }
                }
            }

            _context.OrderDetails.RemoveRange(order.OrderDetails!);
            _context.Orders.Remove(order);

            await _context.SaveChangesAsync();

            // 🚀 CẬP NHẬT TotalSpent VÀ TIER cho KHÁCH HÀNG sau khi xóa đơn hàng
            await UpdateCustomerTotalSpentAndTier(customerId);

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        // POST: Orders/CancelConfirmed
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Nhân viên bán hàng, Giám đốc")]
        public async Task<IActionResult> CancelConfirmed(int id, string cancelReason, string? customReason)
        {
            var order = await _context.Orders
                .Include(o => o.OrderDetails)
                .ThenInclude(od => od.Product)
                .FirstOrDefaultAsync(o => o.Id == id);

            if (order == null) return NotFound();
            if (order.Status == OrderStatus.Cancelled)
            {
                TempData["ErrorMessage"] = "Đơn hàng này đã bị hủy trước đó.";
                return RedirectToAction(nameof(Index));
            }

            int customerId = order.CustomerId;

            if (cancelReason == "Khác")
            {
                cancelReason = !string.IsNullOrWhiteSpace(customReason)
                    ? $"Khác - {customReason}"
                    : "Khác";
            }

            // Hoàn tác tồn kho
            foreach (var detail in order.OrderDetails!)
            {
                var product = await _context.Products.FindAsync(detail.ProductId);
                if (product != null)
                {
                    product.Quantity += detail.Quantity;
                }
            }

            order.Status = OrderStatus.Cancelled;
            order.CancelReason = cancelReason;
            order.CancelledAt = DateTime.Now;
            order.CancelledBy = User.Identity?.Name ?? "Không xác định";

            await _context.SaveChangesAsync();

            // 🚀 CẬP NHẬT TotalSpent VÀ TIER cho KHÁCH HÀNG sau khi hủy đơn hàng
            await UpdateCustomerTotalSpentAndTier(customerId);

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Đơn hàng #{order.Id} đã được hủy thành công.";
            return RedirectToAction(nameof(Index));
        }

        // ... (Các Action LoadProductsPartial và AdvanceStatus giữ nguyên) ...

        [Authorize(Roles = "Giám đốc, Nhân viên bán hàng")]
        public async Task<IActionResult> LoadProductsPartial(int? page)
        {
            int pageSize = 8;
            int pageNumber = page ?? 1;
            var products = await _context.Products
                .Include(p => p.Category)
                .Where(p => p.Status)
                .ToPagedListAsync(pageNumber, pageSize);

            return PartialView("_ProductListPartial", products);
        }

        [Authorize(Roles = "Nhân viên bán hàng, Giám đốc")]
        public async Task<IActionResult> Cancel(int id)
        {
            var order = await _context.Orders.FirstOrDefaultAsync(o => o.Id == id);
            if (order == null) return NotFound();

            if (order.Status == OrderStatus.Cancelled)
                return Json(new { success = false, message = "Đơn hàng này đã bị hủy trước đó." });

            return Json(new { success = true });
        }

        [HttpPost]
        [Authorize(Roles = "Nhân viên bán hàng, Giám đốc")]
        public async Task<IActionResult> AdvanceStatus(int id)
        {
            var order = await _context.Orders.FindAsync(id);
            if (order == null) return NotFound();

            switch (order.Status)
            {
                case OrderStatus.Pending:
                    order.Status = OrderStatus.Confirmed;
                    break;
                case OrderStatus.Confirmed:
                    order.Status = OrderStatus.Picking;
                    break;
                case OrderStatus.Picking:
                    order.Status = OrderStatus.Shipping;
                    break;
                case OrderStatus.Shipping:
                    order.Status = OrderStatus.Delivered;
                    break;
                case OrderStatus.Delivered:
                    return Json(new { success = false, message = "Đơn hàng đã hoàn thành, không thể chuyển trạng thái tiếp." });
                case OrderStatus.Cancelled:
                    return Json(new { success = false, message = "Đơn hàng đã hủy, không thể chuyển trạng thái." });
                default:
                    return Json(new { success = false, message = "Trạng thái không hợp lệ." });
            }

            await _context.SaveChangesAsync();
            return Json(new { success = true, newStatus = order.Status.ToString() });
        }
    }
}