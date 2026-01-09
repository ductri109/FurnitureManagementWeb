using FurnitureSalesSystemCustomerSite.Data; // Thay bằng namespace chứa DbContext của bạn
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace FurnitureSalesSystem.Controllers // Namespace của Controller Khách hàng
{
    public class ChatController : Controller
    {
        private readonly ApplicationDbContext _db;

        public ChatController(ApplicationDbContext db)
        {
            _db = db;
        }

        public IActionResult Index()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (userId == null)
                return RedirectToAction("Login", "Account");

            ViewBag.CustomerId = userId;
            return View();
        }

        // Hàm này chạy trên Project Client, truy vấn trực tiếp DB chung
        [HttpGet]
        public async Task<IActionResult> GetHistory()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId == null) return Unauthorized();

            if (!int.TryParse(userId, out int customerIdInt))
                return BadRequest("Invalid ID");

            var messages = await _db.Messages
                .Where(m => m.ReceiverId == customerIdInt)
                .OrderBy(m => m.SentAt)
                .Select(m => new
                {
                    m.Content,
                    m.SentAt,
                    m.IsFromCustomer // True nếu là khách gửi
                })
                .ToListAsync();

            return Json(messages);
        }
    }
}