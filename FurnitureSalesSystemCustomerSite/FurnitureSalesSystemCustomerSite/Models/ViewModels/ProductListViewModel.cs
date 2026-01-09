using System;
using System.Collections.Generic;

namespace FurnitureSalesSystemCustomerSite.Models.ViewModels
{
    public class ProductListViewModel
    {
        public List<ProductRender> Products { get; set; } = new List<ProductRender>();
        public List<CategoryRender> Categories { get; set; } = new List<CategoryRender>();
        public int CurrentPage { get; set; }
        public int TotalPages { get; set; }
        public int? CurrentCategoryId { get; set; }
    }

    public class CategoryRender
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public int ProductCount { get; set; }
    }

    public class ProductRender
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string ImageUrl { get; set; }
        public decimal OriginalPrice { get; set; }

        // Các trường hỗ trợ tính toán giảm giá
        public decimal? SalePrice { get; set; }
        public DateTime? SaleStartDate { get; set; }
        public DateTime? SaleEndDate { get; set; }

        // Logic kiểm tra giảm giá (Chạy trên RAM sau khi lấy dữ liệu)
        public bool IsOnSale
        {
            get
            {
                if (!SalePrice.HasValue || SalePrice.Value <= 0) return false;
                if (SalePrice.Value >= OriginalPrice) return false;
                var now = DateTime.Now;
                if (SaleStartDate.HasValue && now < SaleStartDate.Value) return false;
                if (SaleEndDate.HasValue && now > SaleEndDate.Value) return false;
                return true;
            }
        }

        // Giá hiển thị cuối cùng
        public decimal DisplayPrice => IsOnSale ? SalePrice.Value : OriginalPrice;

        // Phần trăm giảm giá
        public int DiscountPercentage => IsOnSale && OriginalPrice > 0
            ? (int)Math.Round((1 - (SalePrice.Value / OriginalPrice)) * 100)
            : 0;
    }
}