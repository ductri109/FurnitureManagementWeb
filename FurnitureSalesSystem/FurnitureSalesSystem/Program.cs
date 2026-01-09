using FurnitureSalesSystem.Hubs;
using FurnitureSalesSystem.Data;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// ===============================
//       ADD SERVICES
// ===============================

// MVC
builder.Services.AddControllersWithViews()
    .AddNewtonsoftJson(options =>
    {
        // THÊM CẤU HÌNH NÀY để bỏ qua các mối quan hệ vòng lặp
        options.SerializerSettings.ReferenceLoopHandling = Newtonsoft.Json.ReferenceLoopHandling.Ignore;
    });

// SignalR
builder.Services.AddSignalR();

// Database
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
Console.WriteLine("🔗 USING DATABASE: " + connectionString);

// Identity
builder.Services.AddIdentity<IdentityUser, IdentityRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    // Cho phép gửi Cookie qua Cross-Origin (từ port 7240 sang 7154)
    options.Cookie.SameSite = SameSiteMode.None;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always; // Yêu cầu phải chạy HTTPS

    // Cấu hình đường dẫn login (như cũ của bạn)
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
});

builder.Services.Configure<IdentityOptions>(options =>
{
    options.Lockout.AllowedForNewUsers = true;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
    options.Lockout.MaxFailedAccessAttempts = 5;
});

// ⭐ CORS cho phép CustomerSite kết nối tới Hub
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowCustomerSite", policy =>
    {
        policy.WithOrigins(
                "https://localhost:7240",   // CustomerSite (Frontend)
                "https://localhost:7154"    // Nếu AdminSite cần tự connect
            )
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});

QuestPDF.Settings.License = LicenseType.Community;

var app = builder.Build();

// ===============================
//       DATABASE SEED (OPTION)
// ===============================
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var context = services.GetRequiredService<ApplicationDbContext>();

    //await AppDbInitializer.ResetDatabase(context);
    //await AppDbInitializer.SeedRolesAndAdminAsync(services);      // 🔁 Seed lại
    //await AppDbInitializer.SeedCategoriesAsync(context);
    //await AppDbInitializer.SeedProductsAsync(context);
    //await AppDbInitializer.SeedCustomersAsync(context);
    //await AppDbInitializer.SeedOrdersAsync(context);
}

// ===============================
//       MIDDLEWARE PIPELINE
// ===============================
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

// ⭐ Bật CORS trước Authentication
app.UseCors("AllowCustomerSite");

app.UseAuthentication();
app.UseAuthorization();

// ===============================
//       ROUTING
// ===============================

// Areas (Admin)
app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}"
);

// Default
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}"
);

// ⭐ Map Hub
app.MapHub<ChatHub>("/chathub");

// ===============================
app.Run();
