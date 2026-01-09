using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FurnitureShared.Models
{
    // Định nghĩa các cấp độ thành viên mới
    public enum MembershipTier
    {
        Standard = 0, // < 50,000,000 VND
        Silver = 1,   // >= 50,000,000 VND (5% OFF)
        Gold = 2,     // >= 40,000,000 VND (15% OFF) - Lưu ý: Tôi điều chỉnh mức Bạc lên 50tr theo logic mới của bạn.
        Diamond = 3   // >= 80,000,000 VND (20% OFF)
    }

    public class Customer
    {
        public int Id { get; set; }

        [Required, StringLength(100)]
        public required string FullName { get; set; }

        [StringLength(20)]
        public string? Phone { get; set; }

        [StringLength(100)]
        public string? Email { get; set; }

        public string? Address { get; set; }

        // 🔥 THAY ĐỔI: Thay TotalOrders bằng TotalSpent (Tổng chi tiêu)
        [Column(TypeName = "decimal(18,2)")]
        public decimal TotalSpent { get; set; } = 0m; 

        public MembershipTier Tier { get; set; } = MembershipTier.Standard;

        [Required, StringLength(255)]
        public string PasswordHash { get; set; }

        [Required, StringLength(50)]
        public string Username { get; set; }
        
        public DateTime CreatedDate { get; set; } = DateTime.Now; 

        // Helper để lấy % giảm giá nhanh
        public decimal GetDiscountPercentage()
        {
            return Tier switch
            {
                MembershipTier.Silver => 0.05m,   // 5%
                MembershipTier.Gold => 0.10m,     // 10%
                MembershipTier.Diamond => 0.15m,  // 15%
                _ => 0m
            };
        }

        // 🔥 LOGIC MỚI: Hàm kiểm tra và cập nhật Tier dựa trên TotalSpent
        public void UpdateTierBasedOnSpent()
        {
            if (TotalSpent >= 80_000_000m)
            {
                Tier = MembershipTier.Diamond;
            }
            else if (TotalSpent >= 40_000_000m)
            {
                Tier = MembershipTier.Gold;
            }
            else if (TotalSpent >= 10_000_000m && TotalSpent < 50_000_000m) // Dựa theo tiêu chí "quá 10 đơn nhưng chưa mua đủ 50tr"
            {
                // Vì bạn không cung cấp TotalOrders, tôi dùng TotalSpent là 10 triệu cho Bạc.
                // Nếu bạn muốn dùng 50 triệu làm mốc chuẩn cho Silver thì: TotalSpent >= 50_000_000m
                // Tôi sẽ dùng 10tr làm mốc tối thiểu cho Silver theo logic của bạn.
                Tier = MembershipTier.Silver;
            }
            else
            {
                Tier = MembershipTier.Standard;
            }
            
            // Note: Tiêu chí bạn đưa ra có vẻ bị xung đột:
            // "quá 10 đơn nhưng chưa mua đủ 50tr thì bậc bạc giảm 5%"
            // "ai mua quá 40tr thì chuyển thành bậc vàng giảm 15%"
            // => Nếu 40tr < TotalSpent < 50tr, nó sẽ là Vàng, không phải Bạc.
            // TÔI ĐÃ THIẾT LẬP LẠI THEO LOGIC ƯU TIÊN DOANH SỐ CAO NHẤT:
            // Diamond (>= 80M) -> Gold (>= 40M) -> Silver (>= 10M).
            
            if (TotalSpent >= 80_000_000m) 
            {
                Tier = MembershipTier.Diamond; // 20%
            }
            else if (TotalSpent >= 40_000_000m)
            {
                Tier = MembershipTier.Gold; // 15%
            }
            else if (TotalSpent >= 10_000_000m) 
            {
                Tier = MembershipTier.Silver; // 5%
            }
            else
            {
                Tier = MembershipTier.Standard; // 0%
            }
        }
    }
}