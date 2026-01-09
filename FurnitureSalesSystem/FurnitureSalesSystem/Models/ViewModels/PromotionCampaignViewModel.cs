using System.ComponentModel.DataAnnotations;

namespace FurnitureSalesSystem.Models.ViewModels
{
    public class PromotionCampaignViewModel
    {
        [Display(Name = "Tên chiến dịch")]
        public string CampaignName { get; set; } // VD: "Xả kho đón Tết"

        [Display(Name = "Áp dụng cho Danh mục")]
        public int? TargetCategoryId { get; set; } // Null = Áp dụng tất cả

        [Required, Range(1, 100, ErrorMessage = "Phần trăm giảm từ 1 - 100")]
        [Display(Name = "Phần trăm giảm giá (%)")]
        public int DiscountPercentage { get; set; }

        [Required]
        [Display(Name = "Ngày bắt đầu")]
        public DateTime StartDate { get; set; }

        [Required]
        [Display(Name = "Ngày kết thúc")]
        public DateTime EndDate { get; set; }
    }
}