using FurnitureSalesSystem.Data;
using FurnitureShared.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;

namespace FurnitureSalesSystem.Hubs
{
    [AllowAnonymous]
    public class ChatHub : Hub
    {
        private readonly ApplicationDbContext _db;

        public ChatHub(ApplicationDbContext db)
        {
            _db = db;
        }

        public override async Task OnConnectedAsync()
        {
            var userId = Context.User?.FindFirstValue(ClaimTypes.NameIdentifier);
            var role = Context.User?.FindFirstValue(ClaimTypes.Role);

            if (!string.IsNullOrEmpty(userId) && IsAdminRole(role))
            {
                await Groups.AddToGroupAsync(Context.ConnectionId, "Admins");
                Console.WriteLine($"✅ ADMIN Connected: {userId}");
            }
            else
            {
                Console.WriteLine("⚠️ GUEST Connected");
            }

            await base.OnConnectedAsync();
        }

        public override async Task OnDisconnectedAsync(Exception? exception)
        {
            var userId = Context.User?.FindFirstValue(ClaimTypes.NameIdentifier);
            var role = Context.User?.FindFirstValue(ClaimTypes.Role);

            if (!string.IsNullOrEmpty(userId) && IsAdminRole(role))
            {
                await Groups.RemoveFromGroupAsync(Context.ConnectionId, "Admins");
            }

            await base.OnDisconnectedAsync(exception);
        }

        public async Task JoinRoom(int customerId)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, $"Customer-{customerId}");
        }

        public async Task SendMessage(int receiverId, string content)
        {
            var senderId = Context.User?.FindFirstValue(ClaimTypes.NameIdentifier);
            var role = Context.User?.FindFirstValue(ClaimTypes.Role);
            bool isAdmin = IsAdminRole(role);

            if (string.IsNullOrWhiteSpace(content)) return;

            // Logic: ReceiverId trong DB lưu ID của Khách hàng để gom nhóm hội thoại
            string actualSenderId = isAdmin ? senderId! : receiverId.ToString();

            var message = new Message
            {
                SenderId = actualSenderId,
                ReceiverId = receiverId,
                Content = content,
                SentAt = DateTime.UtcNow,
                IsFromCustomer = !isAdmin,
                IsRead = isAdmin // Admin gửi thì coi như đã đọc
            };

            _db.Messages.Add(message);
            await _db.SaveChangesAsync();

            // Gửi realtime
            if (isAdmin)
            {
                // 1. Gửi cho Khách hàng (Group)
                await Clients.Group($"Customer-{receiverId}").SendAsync("ReceiveMessage", message);

                // 2. QUAN TRỌNG: Gửi lại cho Admin (chính người gửi) để hiện lên màn hình ngay lập tức
                // Note: Admin cũng cần listen event này
                await Clients.Caller.SendAsync("ReceiveMessage", message);
            }
            else
            {
                // Khách gửi -> Báo cho Admin
                await Clients.Group("Admins").SendAsync("ReceiveMessage", message);
                await Clients.Caller.SendAsync("ReceiveMessage", message);
            }
        }

        private bool IsAdminRole(string? role)
        {
            return role == "Giám đốc" || role == "Nhân viên kho" || role == "Nhân viên bán hàng";
        }
    }
}