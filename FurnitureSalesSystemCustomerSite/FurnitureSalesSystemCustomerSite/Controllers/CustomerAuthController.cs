using FurnitureSalesSystemCustomerSite.Data;
using FurnitureSalesSystemCustomerSite.Models;
using FurnitureShared.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace FurnitureSalesSystemCustomerSite.Controllers
{
    public class AccountController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AccountController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public IActionResult Register(string? returnUrl = null)
        {
            if (User.Identity.IsAuthenticated)
                return RedirectToAction("Index", "Home");

            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Register(RegisterViewModel model, string? returnUrl = null)
        {
            if (User.Identity.IsAuthenticated)
                return RedirectToAction("Index", "Home");

            if (!ModelState.IsValid)
                return View(model);

            var exists = await _context.Customers.AnyAsync(c => c.Email == model.Email);
            if (exists)
            {
                ModelState.AddModelError("Email", "Email đã được sử dụng.");
                ModelState.AddModelError("Username", "Tên đăng nhập đã được sử dụng.");
                return View(model);
            }

            var customer = new Customer
            {
                FullName = model.FullName,
                Username = model.Username,
                Email = model.Email,
                Phone = model.Phone,
                Address = model.Address,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(model.Password)
            };

            _context.Customers.Add(customer);
            await _context.SaveChangesAsync();

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, customer.Id.ToString()),
                new Claim(ClaimTypes.Name, customer.FullName),
                new Claim("Username", customer.Username),
                new Claim("Email", customer.Email),
                new Claim("Phone", customer.Phone ?? string.Empty), // Thêm SĐT từ DB
                new Claim("Address", customer.Address ?? string.Empty) // Thêm Địa chỉ từ DB
            };

            var identity = new ClaimsIdentity(claims, "CustomerCookie");
            var principal = new ClaimsPrincipal(identity);

            await HttpContext.SignInAsync("CustomerCookie", principal);

            HttpContext.Session.SetInt32("CustomerId", customer.Id);
            HttpContext.Session.SetString("CustomerName", customer.FullName);

            if (!string.IsNullOrEmpty(returnUrl))
                return Redirect(returnUrl);

            return RedirectToAction("Index", "Home");
        }


        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            if (User.Identity.IsAuthenticated)
                return RedirectToAction("Index", "Home");

            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Login(string identifier, string password, string? returnUrl = null)
        {
            if (User.Identity.IsAuthenticated)
                return RedirectToAction("Index", "Home");

            var customer = await _context.Customers
                .FirstOrDefaultAsync(c => c.Email == identifier || c.Username == identifier);

            if (customer == null || !BCrypt.Net.BCrypt.Verify(password, customer.PasswordHash))
            {
                ViewBag.Error = "Sai tên đăng nhập/email hoặc mật khẩu.";
                return View();
            }

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, customer.Id.ToString()),
                new Claim(ClaimTypes.Name, customer.FullName),
                new Claim("Username", customer.Username),
                new Claim("Email", customer.Email),
                new Claim("Phone", customer.Phone ?? string.Empty), // Thêm SĐT từ DB
                new Claim("Address", customer.Address ?? string.Empty) // Thêm Địa chỉ từ DB
            };


            var identity = new ClaimsIdentity(claims, "CustomerCookie");
            var principal = new ClaimsPrincipal(identity);

            await HttpContext.SignInAsync("CustomerCookie", principal, new AuthenticationProperties
            {
                IsPersistent = true,
                ExpiresUtc = DateTimeOffset.UtcNow.AddMinutes(30)
            });

            HttpContext.Session.SetInt32("CustomerId", customer.Id);
            HttpContext.Session.SetString("CustomerName", customer.FullName);

            // Nếu có ReturnUrl → chuyển về checkout
            if (!string.IsNullOrEmpty(returnUrl))
                return Redirect(returnUrl);

            return RedirectToAction("Index", "Home");
        }


        // Đăng xuất
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync("CustomerCookie");
            HttpContext.Session.Clear();
            return RedirectToAction("Index", "Home");
        }

    }
}
