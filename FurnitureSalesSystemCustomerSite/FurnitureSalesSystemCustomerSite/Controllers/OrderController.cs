using FurnitureSalesSystemCustomerSite.Data;
using FurnitureSalesSystemCustomerSite.Models;
using FurnitureShared.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Text.Json;

public class OrderController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public OrderController(ApplicationDbContext context, IHttpContextAccessor httpContextAccessor)
    {
        _context = context;
        _httpContextAccessor = httpContextAccessor;
    }

    // GET: Checkout page
    public async Task<IActionResult> Checkout(int? productId)
    {
        var cartJson = _httpContextAccessor.HttpContext.Session.GetString("Cart");
        var cart = string.IsNullOrEmpty(cartJson)
            ? new List<CartItem>()
            : JsonSerializer.Deserialize<List<CartItem>>(cartJson) ?? new List<CartItem>();

        // Lấy thông tin khách hàng (nếu đã đăng nhập) để tính chiết khấu trong View
        Customer? customer = null;
        if (User.Identity?.IsAuthenticated == true)
        {
            var customerIdClaim = User.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier)?.Value;
            if (int.TryParse(customerIdClaim, out int customerId))
            {
                customer = await _context.Customers.FindAsync(customerId);
            }
        }

        // 2. Nếu có productId (Bấm từ nút Mua Ngay) -> GỘP VÀO GIỎ HÀNG
        if (productId.HasValue)
        {
            var product = await _context.Products.FindAsync(productId.Value);

            if (product != null)
            {
                var existingItem = cart.FirstOrDefault(x => x.ProductId == productId.Value);

                if (existingItem != null)
                {
                    existingItem.Quantity += 1;
                }
                else
                {
                    cart.Add(new CartItem
                    {
                        ProductId = product.Id,
                        Name = product.Name,
                        Price = product.FinalPrice,
                        Quantity = 1,
                        Image = product.Image
                    });
                }

                // 3. CẬP NHẬT LẠI SESSION
                var newCartJson = JsonSerializer.Serialize(cart);
                _httpContextAccessor.HttpContext.Session.SetString("Cart", newCartJson);

                // 4. Redirect lại về chính trang Checkout nhưng không kèm productId
                return RedirectToAction("Checkout");
            }
        }

        // Truyền Customer (đã có Tier và DiscountRate) sang View
        ViewBag.Customer = customer;

        // Trả về View với giỏ hàng đã gộp đầy đủ
        return View(cart);
    }

    [HttpPost]
    public async Task<IActionResult> PlaceOrder(string? customerNote, string? shippingPhone, string? shippingAddress)
    {
        if (string.IsNullOrWhiteSpace(shippingPhone) || string.IsNullOrWhiteSpace(shippingAddress))
        {
            return Json(new { success = false, message = "Vui lòng cung cấp đầy đủ Số điện thoại và Địa chỉ giao hàng." });
        }

        using var transaction = await _context.Database.BeginTransactionAsync();
        try
        {
            var cartJson = _httpContextAccessor.HttpContext.Session.GetString("Cart");
            var cart = string.IsNullOrEmpty(cartJson)
                ? new List<CartItem>()
                : JsonSerializer.Deserialize<List<CartItem>>(cartJson) ?? new List<CartItem>();

            if (!cart.Any()) return Json(new { success = false, message = "Giỏ hàng trống" });

            // 2. Lấy Customer & Kiểm tra đăng nhập
            var customerIdClaim = User.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(customerIdClaim) || !int.TryParse(customerIdClaim, out int customerId))
                return Json(new { success = false, message = "Vui lòng đăng nhập để đặt hàng." });

            var customer = await _context.Customers.FindAsync(customerId);
            if (customer == null) return Json(new { success = false, message = "Lỗi thông tin khách hàng" });

            // --- 🔥 SỬA LOGIC 1: LẤY CHIẾT KHẤU TỪ MODEL 🔥 ---
            decimal discountRate = customer.GetDiscountPercentage();
            // -------------------------------------------------------

            var order = new Order
            {
                CustomerId = customer.Id,
                // UserId của Order là ID của IdentityUser, nhưng ở đây dùng Username của Customer để dễ truy vết.
                UserId = customer.Username,
                CustomerNote = customerNote,
                OrderDate = DateTime.Now,
                Status = OrderStatus.Pending,
                ShippingAddress = shippingAddress,
                ShippingPhone = shippingPhone,
                OrderDetails = new List<OrderDetail>()
            };

            decimal orderSubTotal = 0m;

            foreach (var c in cart)
            {
                var product = await _context.Products.FindAsync(c.ProductId);
                if (product == null) continue;

                if (product.Quantity < c.Quantity)
                {
                    return Json(new { success = false, message = $"Sản phẩm '{product.Name}' chỉ còn lại {product.Quantity}, không đủ." });
                }

                // Trừ tồn kho
                product.Quantity -= c.Quantity;

                // --- 🔥 SỬA LOGIC 2: ÁP DỤNG GIÁ ĐÃ GIẢM VÀO ĐƠN HÀNG ---
                decimal originalPrice = product.FinalPrice;
                decimal discountAmountPerUnit = originalPrice * discountRate;
                decimal finalUnitPrice = originalPrice - discountAmountPerUnit;

                // Tính Subtotal để sau này tính TotalSpent
                orderSubTotal += (finalUnitPrice * c.Quantity);

                order.OrderDetails.Add(new OrderDetail
                {
                    ProductId = product.Id,
                    Quantity = c.Quantity,
                    // Lưu giá đã giảm vào DB
                    UnitPrice = finalUnitPrice
                });
            }

            if (!order.OrderDetails.Any()) return Json(new { success = false, message = "Lỗi xử lý sản phẩm" });

            // Tổng tiền cuối cùng của đơn hàng (Đã áp dụng chiết khấu)
            order.TotalAmount = orderSubTotal;

            // --- 🔥 SỬA LOGIC 3: CẬP NHẬT TOTAL SPENT VÀ THĂNG HẠNG TỰ ĐỘNG 🔥 ---

            // 1. Cần tính tổng chi tiêu hiện tại (Bao gồm đơn hàng này)
            // LƯU Ý: Ta không nên dùng customer.TotalSpent vì nó chưa được cập nhật.
            // Thay vào đó, ta sẽ cộng dồn TotalAmount này vào TotalSpent của khách hàng 
            // VÀ SAU ĐÓ chạy logic cập nhật Tier (UpdateTierBasedOnSpent)

            // Cập nhật TotalSpent (Thêm số tiền của đơn hàng này vào TotalSpent hiện tại)
            // LƯU Ý: Đây chỉ là cập nhật tạm thời để gọi UpdateTierBasedOnSpent.
            // Logic chuẩn trong AdminController nên tính lại TotalSpent từ DB.
            customer.TotalSpent += order.TotalAmount;

            // Cập nhật cấp độ thành viên dựa trên TotalSpent mới (Logic hardcode trong Model)
            customer.UpdateTierBasedOnSpent();
            // --------------------------------------------------------------------------

            _context.Orders.Add(order);
            await _context.SaveChangesAsync(); // Lưu Order, cập nhật tồn kho, TotalSpent và Tier
            await transaction.CommitAsync();

            _httpContextAccessor.HttpContext.Session.Remove("Cart");

            return Json(new
            {
                success = true,
                message = $"Đặt hàng thành công! Bạn hiện là thành viên hạng {customer.Tier} (Chiết khấu {discountRate * 100}%)"
            });
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            return Json(new { success = false, message = "Lỗi hệ thống: " + ex.Message });
        }
    }

    // 1. Danh sách đơn hàng của tôi
    [Authorize]
    public async Task<IActionResult> MyOrders()
    {
        var customerIdClaim = User.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(customerIdClaim) || !int.TryParse(customerIdClaim, out int customerId))
            return RedirectToAction("Login", "Account");

        var orders = await _context.Orders
            .Include(o => o.OrderDetails)
            .Where(o => o.CustomerId == customerId)
            .OrderByDescending(o => o.OrderDate)
            .ToListAsync();

        return View(orders);
    }

    // 2. Chi tiết theo dõi đơn hàng
    [Authorize]
    public async Task<IActionResult> Tracking(int id)
    {
        var customerIdClaim = User.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(customerIdClaim) || !int.TryParse(customerIdClaim, out int customerId))
            return RedirectToAction("Login", "Account");

        var order = await _context.Orders
            .Include(o => o.OrderDetails)
            .ThenInclude(od => od.Product)
            .FirstOrDefaultAsync(o => o.Id == id && o.CustomerId == customerId);

        if (order == null) return NotFound();

        return View(order);
    }
}