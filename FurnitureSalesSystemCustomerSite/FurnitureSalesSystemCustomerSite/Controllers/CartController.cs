using FurnitureSalesSystemCustomerSite.Models;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;
using FurnitureSalesSystemCustomerSite.Data;

public class CartController : Controller
{
    private readonly ApplicationDbContext _context;
    private const string SessionCartKey = "Cart";

    public CartController(ApplicationDbContext context)
    {
        _context = context;
    }

    private List<CartItem> GetCart()
    {
        var data = HttpContext.Session.GetString(SessionCartKey);
        if (string.IsNullOrEmpty(data)) return new List<CartItem>();
        return JsonSerializer.Deserialize<List<CartItem>>(data) ?? new List<CartItem>();
    }

    private void SaveCart(List<CartItem> cart)
    {
        HttpContext.Session.SetString(SessionCartKey, JsonSerializer.Serialize(cart));
    }

    // AJAX: Add to cart
    [HttpPost]
    // [ValidateAntiForgeryToken] // tạm bỏ để test
    public IActionResult AddToCart(int productId, int quantity = 1)
    {
        var product = _context.Products.Find(productId);
        if (product == null)
            return Json(new { success = false, message = "Sản phẩm không tồn tại" });

        var cart = GetCart();
        var item = cart.FirstOrDefault(x => x.ProductId == productId);
        if (item == null)
        {
            cart.Add(new CartItem
            {
                ProductId = product.Id,
                Name = product.Name,
                Image = product.Image,
                Price = product.FinalPrice,
                Quantity = Math.Max(1, quantity)
            });
        }
        else
        {
            item.Price = product.FinalPrice;
            item.Quantity += Math.Max(1, quantity);
        }

        SaveCart(cart);

        return Json(new { success = true, count = cart.Sum(x => x.Quantity) });
    }

    [HttpPost]
    public IActionResult Remove(int productId)
    {
        var cart = GetCart();
        var item = cart.FirstOrDefault(x => x.ProductId == productId);
        if (item != null) cart.Remove(item);
        SaveCart(cart);
        return Json(new { success = true, count = cart.Sum(x => x.Quantity) });
    }

    [HttpGet]
    public IActionResult GetDropdown()
    {
        var cart = GetCart();
        return PartialView("_CartDropdown", cart);
    }

    public IActionResult Index()
    {
        var cart = GetCart();
        return View(cart);
    }
}
