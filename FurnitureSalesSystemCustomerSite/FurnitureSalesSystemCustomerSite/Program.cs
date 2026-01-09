using FurnitureSalesSystemCustomerSite.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.Cookies;

var builder = WebApplication.CreateBuilder(args);

// ===============================
//       DATABASE
// ===============================
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// ===============================
//       AUTHENTICATION
// ===============================
builder.Services.AddAuthentication("CustomerCookie")
    .AddCookie("CustomerCookie", options =>
    {
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        options.Cookie.SameSite = SameSiteMode.None;
        options.LoginPath = "/Account/Login";
    });

builder.Services.AddSession(options =>
{
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.Cookie.SameSite = SameSiteMode.None;
});




builder.Services.AddAuthorization();

// IHttpContextAccessor
builder.Services.AddHttpContextAccessor();


// ===============================
//       MVC + SIGNALR
// ===============================
builder.Services.AddControllersWithViews();
builder.Services.AddSignalR();


// ===============================
//       CORS — ALLOW ADMIN SITE
// ===============================
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowChat", policy =>
    {
        policy
            .WithOrigins(
                "https://localhost:7154"  // AdminSite host SignalR Hub
            )
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials()
            .SetIsOriginAllowed(origin => true);
    });
});


var app = builder.Build();

// ===============================
//       MIDDLEWARE PIPELINE
// ===============================
app.UseCors("AllowChat");

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseSession();
app.UseAuthentication();
app.UseAuthorization();


// ===============================
//       ROUTING
// ===============================
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}"
);

app.Run();
