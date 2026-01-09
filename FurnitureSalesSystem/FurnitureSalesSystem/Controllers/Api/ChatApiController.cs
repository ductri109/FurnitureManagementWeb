using FurnitureSalesSystem.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FurnitureSalesSystem.Controllers.Api
{
    [Route("api/[controller]")]
    [ApiController]
    public class ChatApiController : ControllerBase
    {
        private readonly ApplicationDbContext _db;

        public ChatApiController(ApplicationDbContext db)
        {
            _db = db;
        }

        // GET: api/chat/history/123
        [HttpGet("history/{customerId}")]
        public async Task<IActionResult> GetChatHistory(int customerId)
        {
            var customerIdStr = customerId.ToString();

            // Lấy tin nhắn giữa Admin và Customer này
            // Logic tương tự như Admin Controller nhưng dành cho Client
            var messages = await _db.Messages
                .Where(m =>
                    (m.ReceiverId == customerId && !m.IsFromCustomer) || // Admin gửi cho Customer này
                    (m.SenderId == customerIdStr && m.IsFromCustomer)    // Customer này gửi đi
                )
                .OrderBy(m => m.SentAt)
                .Select(m => new
                {
                    m.Id,
                    m.Content,
                    m.SentAt,
                    m.IsFromCustomer,
                    m.SenderId,
                    // Format lại thời gian cho dễ dùng ở client nếu cần
                    TimeStr = m.SentAt.ToLocalTime().ToString("HH:mm dd/MM/yyyy")
                })
                .ToListAsync();

            return Ok(messages);
        }
    }
}