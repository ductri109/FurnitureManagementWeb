using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FurnitureShared.Models
{
    public class Product
    {
        public int Id { get; set; }

        [Required, StringLength(200)]
        public string Name { get; set; }

        [Precision(18,2)]
        public decimal Price { get; set; }

        public int Quantity { get; set; }

        public int CategoryId { get; set; }
        public Category? Category { get; set; } // Giả định Category Model tồn tại

        [StringLength(1000)]
        public string? Description { get; set; }

        [StringLength(300)]
        public string? Image { get; set; }

        public bool Status { get; set; } = true;
        
        // GIỮ NGUYÊN TÊN CreatedAt: Cần nhớ cập nhật Controller
        public DateTime CreatedAt { get; set; } = DateTime.Now; 
        public DateTime? UpdatedAt { get; set; }
        
        // 🔥 KHẮC PHỤC LỖI CS1061: Cần có để liên kết với Order và tính toán Sản phẩm bán chạy
        // Giả định OrderDetail Model tồn tại.
        public ICollection<OrderDetail> OrderDetails { get; set; } = new List<OrderDetail>();

        // ==========================================
        // THÊM CÁC TRƯỜNG CHO CHỨC NĂNG GIẢM GIÁ
        // ==========================================

        [Display(Name = "Giá khuyến mãi")]
        [Precision(18, 2)] 
        public decimal? SalePrice { get; set; } // Cho phép null

        [Display(Name = "Bắt đầu giảm")]
        public DateTime? SaleStartDate { get; set; }

        [Display(Name = "Kết thúc giảm")]
        public DateTime? SaleEndDate { get; set; }

        // ==========================================
        // LOGIC TÍNH TOÁN (Không lưu vào DB)
        // ==========================================

        /// <summary>
        /// Kiểm tra xem sản phẩm có đang trong đợt giảm giá hợp lệ không
        /// </summary>
        [NotMapped]
        public bool IsOnSale
        {
            get
            {
                // 1. Phải có giá sale và giá sale > 0
                if (!SalePrice.HasValue || SalePrice.Value <= 0) return false;

                // 2. Giá sale phải nhỏ hơn giá gốc (tránh logic sai)
                if (SalePrice.Value >= Price) return false;

                var now = DateTime.Now;

                // 3. Nếu có ngày bắt đầu và chưa đến ngày đó -> False
                if (SaleStartDate.HasValue && now < SaleStartDate.Value) return false;

                // 4. Nếu có ngày kết thúc và đã qua ngày đó -> False
                if (SaleEndDate.HasValue && now > SaleEndDate.Value) return false;

                return true;
            }
        }

        /// <summary>
        /// Lấy giá cuối cùng (Nếu đang giảm thì lấy giá giảm, không thì lấy giá gốc)
        /// Dùng cái này khi tính tiền giỏ hàng
        /// </summary>
        [NotMapped]
        public decimal FinalPrice => IsOnSale ? SalePrice.Value : Price;

        /// <summary>
        /// Tính phần trăm giảm giá để hiển thị Badge (Ví dụ: -20%)
        /// </summary>
        [NotMapped]
        public int DiscountPercentage
        {
            get
            {
                if (Price == 0 || !IsOnSale) return 0;
                return (int)Math.Round((1 - (SalePrice.Value / Price)) * 100);
            }
        }
    }
}