using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FurnitureShared.Models
{
    public enum OrderStatus
    {
        Pending = 0,        // Chờ xác nhận
        Confirmed = 1,      // Đã xác nhận
        Picking = 2,        // Đang lấy hàng/Đóng gói (Mới)
        Shipping = 3,       // Đang giao hàng (Mới)
        Delivered = 4,      // Giao thành công (Mới)
        Cancelled = 5       // Đã hủy (Đổi index thành 5)
    }

    public class Order
    {
        public int Id { get; set; }

        public int CustomerId { get; set; }

        // Chỉ lưu UserId, không tham chiếu IdentityUser
        [NotMapped]
        public string? UserId { get; set; }

        [MaxLength(255)]
        public string? InternalNote { get; set; }

        [MaxLength(255)]
        public string? CustomerNote { get; set; }

        public DateTime OrderDate { get; set; } = DateTime.Now;

        public OrderStatus Status { get; set; } = OrderStatus.Pending;

        [Column(TypeName = "decimal(12,2)")]
        public decimal TotalAmount { get; set; }

        public ICollection<OrderDetail>? OrderDetails { get; set; }

        public string? CancelReason { get; set; }
        public DateTime? CancelledAt { get; set; }
        public string? CancelledBy { get; set; }

        // Navigation property optional cho view
        public Customer? Customer { get; set; }

        [MaxLength(255)]
        public string? ShippingAddress { get; set; }

        [MaxLength(20)]
        public string? ShippingPhone { get; set; }
    }
}
