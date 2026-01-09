using System.ComponentModel.DataAnnotations;

namespace FurnitureSalesSystem.Models.ViewModels
{
    public class ProductFormViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập tên sản phẩm")]
        [Display(Name = "Tên sản phẩm")]
        public string Name { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập giá bán")]
        [Display(Name = "Giá gốc")]
        public decimal Price { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập số lượng")]
        [Display(Name = "Số lượng")]
        public int Quantity { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn danh mục")]
        [Display(Name = "Danh mục")]
        public int CategoryId { get; set; }

        [Display(Name = "Mô tả")]
        public string? Description { get; set; }

        [Display(Name = "Ảnh sản phẩm")]
        public IFormFile? ImageFile { get; set; }

        public string? ExistingImage { get; set; }

        // ==========================================
        // THÊM MỚI CHO CHỨC NĂNG GIẢM GIÁ
        // ==========================================

        [Display(Name = "Giá khuyến mãi (VNĐ)")]
        public decimal? SalePrice { get; set; } // Nullable: Cho phép để trống

        [Display(Name = "Ngày bắt đầu giảm")]
        public DateTime? SaleStartDate { get; set; }

        [Display(Name = "Ngày kết thúc giảm")]
        public DateTime? SaleEndDate { get; set; }
    }
}