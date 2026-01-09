namespace FurnitureSalesSystem.ViewModels
{
    public class AdminChatUserViewModel
    {
        public int Id { get; set; }
        public string FullName { get; set; }
        public string AvatarUrl { get; set; } // Nếu có
        public int UnreadCount { get; set; }
        public DateTime? LastMessageTime { get; set; }
    }
}