using FurnitureShared.Models;

namespace FurnitureSalesSystemCustomerSite.Models.ViewModels
{
    public class CategoryCardViewModel
    {
        public Category Category { get; set; } = null!;
        public Product? FirstProduct { get; set; }
    }
}
