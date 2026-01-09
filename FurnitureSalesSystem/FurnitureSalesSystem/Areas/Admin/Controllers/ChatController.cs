using FurnitureSalesSystem.Data;
using FurnitureSalesSystem.ViewModels;
using FurnitureShared.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace FurnitureSalesSystem.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Giám đốc,Nhân viên kho,Nhân viên bán hàng")]
    public class ChatController : Controller
    {
        private readonly ApplicationDbContext _db;

        public ChatController(ApplicationDbContext db)
        {
            _db = db;
        }

        // Danh sách khách hàng (CHỈ HIỂN THỊ KHÁCH ĐÃ CÓ TIN NHẮN)
        public async Task<IActionResult> Index()
        {
            // 1. Lấy danh sách ID của các khách hàng đã từng xuất hiện trong bảng Message
            // (Dựa trên logic Hub: ReceiverId luôn là CustomerId dù ai gửi)
            var activeCustomerIds = await _db.Messages
                .Select(m => m.ReceiverId)
                .Distinct()
                .ToListAsync();

            // 2. Chỉ load thông tin của những khách hàng này
            var customersData = await _db.Customers
                .Where(c => activeCustomerIds.Contains(c.Id))
                .ToListAsync();

            var allMessages = await _db.Messages.ToListAsync();

            // 3. Mapping ViewModel
            var chatUsers = customersData.Select(c =>
            {
                var cIdStr = c.Id.ToString();

                // Đếm tin nhắn chưa đọc (Chỉ tính tin KH gửi: IsFromCustomer = true và chưa đọc)
                var unreadCount = allMessages.Count(m =>
                    m.ReceiverId == c.Id && // Thuộc hội thoại của khách này
                    m.IsFromCustomer &&      // Là khách gửi
                    !m.IsRead);              // Chưa đọc

                // Lấy tin nhắn cuối cùng
                var lastMsg = allMessages
                    .Where(m => m.ReceiverId == c.Id)
                    .OrderByDescending(m => m.SentAt)
                    .FirstOrDefault();

                return new AdminChatUserViewModel
                {
                    Id = c.Id,
                    FullName = c.FullName,
                    UnreadCount = unreadCount,
                    LastMessageTime = lastMsg?.SentAt
                };
            })
            .OrderByDescending(x => x.UnreadCount > 0) // Ưu tiên chưa đọc
            .ThenByDescending(x => x.LastMessageTime)  // Mới nhất
            .ToList();

            return View(chatUsers);
        }

        // Chat với 1 customer
        public async Task<IActionResult> ChatWith(string customerId)
        {
            var adminId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!int.TryParse(customerId, out int customerIdInt))
            {
                return BadRequest("Invalid customer ID format.");
            }

            // 1. Đánh dấu tất cả tin nhắn TỪ KHÁCH HÀNG này là ĐÃ ĐỌC ngay lập tức
            // Dùng ExecuteUpdateAsync để update trực tiếp DB mà không cần load entity (Tối ưu hiệu năng)
            await _db.Messages
                .Where(m => m.ReceiverId == customerIdInt && m.IsFromCustomer && !m.IsRead)
                .ExecuteUpdateAsync(s => s.SetProperty(m => m.IsRead, true));

            // 2. Lấy danh sách tin nhắn
            var messages = await _db.Messages
                .Where(m => m.ReceiverId == customerIdInt) // Lấy toàn bộ hội thoại của Customer ID này
                .OrderBy(m => m.SentAt)
                .ToListAsync();

            var customer = await _db.Customers.FindAsync(customerIdInt);

            ViewBag.CustomerAddress = customer?.Address ?? "Trống";
            ViewBag.CustomerEmail = customer?.Email ?? "Trống";
            ViewBag.CustomerPhone = customer?.Phone ?? "Trống";
            ViewBag.CustomerName = customer?.FullName ?? "Khách hàng";
            ViewBag.CustomerId = customerId; // String
            ViewBag.CustomerIdInt = customerIdInt; // Int
            ViewBag.AdminId = adminId;

            return PartialView(messages);
        }

        // Action phụ để đánh dấu đã đọc (Gọi từ AJAX khi đang chat realtime)
        [HttpPost]
        public async Task<IActionResult> MarkAsRead(int customerId)
        {
            await _db.Messages
                .Where(m => m.ReceiverId == customerId && m.IsFromCustomer && !m.IsRead)
                .ExecuteUpdateAsync(s => s.SetProperty(m => m.IsRead, true));
            return Ok();
        }

        // 🌟🌟🌟 CHỨC NĂNG MỚI: Lấy HTML của một dòng khách hàng để thêm vào Sidebar Realtime
        [HttpGet]
        public async Task<IActionResult> GetChatUserRow(int customerId, string messageContent, DateTime sentAt)
        {
            var customer = await _db.Customers.FindAsync(customerId);

            if (customer == null)
            {
                return NotFound();
            }

            var viewModel = new AdminChatUserViewModel
            {
                Id = customerId,
                FullName = customer.FullName,
                UnreadCount = 1, // Khách hàng mới/Có tin mới thì set là 1
                LastMessageTime = sentAt
            };

            // Dùng PartialView để render HTML
            // Note: Chúng ta sẽ tạo Partial View mới ở bước tiếp theo
            return PartialView("_ChatUserRow", new Tuple<AdminChatUserViewModel, string>(viewModel, messageContent));
        }
    }
}