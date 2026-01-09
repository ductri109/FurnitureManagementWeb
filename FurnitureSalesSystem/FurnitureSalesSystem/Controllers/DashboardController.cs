using FurnitureSalesSystem.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using FurnitureShared.Models;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using System.Data;
using System.Linq;
using System.Collections.Generic;
using System;

namespace FurnitureSalesSystem.Areas.Admin.Controllers
{
    [Authorize(Roles = "Giám đốc")]
    [Area("Admin")]
    public class DashboardController : Controller
    {
        private readonly ApplicationDbContext _context;

        public DashboardController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index(string productSort = "newest", string salesPeriod = "all")
        {
            var now = DateTime.Now;

            // --- KHẮC PHỤC LỖI SCOPE: Khai báo biến ở đầu hàm ---
            List<string> revenueLabels = new List<string>();
            List<decimal> revenueData = new List<decimal>();

            // --- 1. XỬ LÝ KHOẢNG THỜI GIAN LỌC (salesPeriod) ---
            DateTime? filterStartDate = null;
            DateTime? filterEndDate = null;
            string periodTitle = "Doanh số bán hàng (Toàn bộ Lịch sử)";

            switch (salesPeriod.ToLower())
            {
                case "year":
                    filterStartDate = new DateTime(now.Year, 1, 1);
                    filterEndDate = now; // Chiếu đến hiện tại
                    periodTitle = $"Doanh số năm {now.Year}";
                    break;
                case "month":
                    filterStartDate = new DateTime(now.Year, now.Month, 1);
                    filterEndDate = now; // Chiếu đến hiện tại
                    periodTitle = $"Doanh số tháng {now.Month}/{now.Year}";
                    break;
                case "week":
                    // Đầu tuần (Thứ Hai)
                    int diff = (7 + (now.DayOfWeek - DayOfWeek.Monday)) % 7;
                    filterStartDate = now.Date.AddDays(-1 * diff);
                    filterEndDate = now; // Chiếu đến hiện tại
                    periodTitle = $"Doanh số tuần từ {filterStartDate:dd/MM}";
                    break;
                case "all":
                default:
                    // Không áp dụng filterStartDate/EndDate
                    break;
            }


            // --- CÁC CHỈ SỐ CƠ BẢN (TỔNG) ---
            var totalProducts = await _context.Products.CountAsync();
            var totalOrders = await _context.Orders.CountAsync();
            var totalCustomers = await _context.Customers.CountAsync();

            // Lấy ngày bắt đầu và kết thúc của tháng hiện tại và tháng trước (cho Stats Cards)
            var currentMonthStart = new DateTime(now.Year, now.Month, 1);
            var lastMonthEnd = currentMonthStart.AddDays(-1);
            var lastMonthStart = new DateTime(lastMonthEnd.Year, lastMonthEnd.Month, 1);

            // --- TÍNH TOÁN CHỈ SỐ THÁNG HIỆN TẠI ---
            var currentMonthRevenue = await _context.Orders
                .Where(o => o.Status == OrderStatus.Delivered && o.OrderDate >= currentMonthStart)
                .SumAsync(o => (decimal?)o.TotalAmount) ?? 0;

            var currentMonthOrders = await _context.Orders
                .CountAsync(o => o.OrderDate >= currentMonthStart);

            var currentMonthCustomers = await _context.Customers
                .CountAsync(c => c.CreatedDate >= currentMonthStart);

            // --- TÍNH TOÁN CHỈ SỐ THÁNG TRƯỚC ---
            var lastMonthRevenue = await _context.Orders
                .Where(o => o.Status == OrderStatus.Delivered && o.OrderDate >= lastMonthStart && o.OrderDate < currentMonthStart)
                .SumAsync(o => (decimal?)o.TotalAmount) ?? 0;

            var lastMonthOrders = await _context.Orders
                .CountAsync(o => o.OrderDate >= lastMonthStart && o.OrderDate < currentMonthStart);

            var lastMonthCustomers = await _context.Customers
                .CountAsync(c => c.CreatedDate >= lastMonthStart && c.CreatedDate < currentMonthStart);

            // --- TÍNH % THAY ĐỔI ---
            decimal CalculateChangePercentage(decimal current, decimal last)
            {
                if (last == 0) return current > 0 ? 100 : 0;
                return ((current - last) / last) * 100;
            }

            ViewBag.RevenueChangePercentage = CalculateChangePercentage(currentMonthRevenue, lastMonthRevenue);
            ViewBag.OrderChangePercentage = CalculateChangePercentage(currentMonthOrders, lastMonthOrders);
            ViewBag.CustomerChangePercentage = CalculateChangePercentage(currentMonthCustomers, lastMonthCustomers);

            // --- THỐNG KÊ TRẠNG THÁI ĐƠN HÀNG ---
            var orderStatusStats = await _context.Orders
                .GroupBy(o => o.Status)
                .Select(g => new { Status = g.Key, Count = g.Count() })
                .ToListAsync();

            // Ánh xạ Enum sang tên tiếng Việt
            var statusMap = new Dictionary<OrderStatus, string>
            {
                { OrderStatus.Pending, "Chờ xác nhận" },
                { OrderStatus.Confirmed, "Đã xác nhận" },
                { OrderStatus.Picking, "Đang lấy hàng" },
                { OrderStatus.Shipping, "Đang giao hàng" },
                { OrderStatus.Delivered, "Giao thành công" },
                { OrderStatus.Cancelled, "Đã hủy" }
            };

            // Gán labels đã chuyển đổi sang tiếng Việt vào ViewBag
            ViewBag.OrderStatusLabels = orderStatusStats
                .Select(s => statusMap.ContainsKey(s.Status) ? statusMap[s.Status] : s.Status.ToString()) // <--- Lấy tên tiếng Việt từ statusMap
                .ToList();
            ViewBag.OrderStatusCounts = orderStatusStats.Select(s => (int)s.Count).ToList();

            // --- 5 ĐƠN HÀNG MỚI NHẤT ---
            var latestOrders = await _context.Orders
                .Include(o => o.Customer)
                .OrderByDescending(o => o.OrderDate)
                .Take(5)
                .ToListAsync();

            // -----------------------------------------------------------------
            // --- XỬ LÝ TRUY VẤN DOANH SỐ (DỰA TRÊN LỌC) ---
            // -----------------------------------------------------------------
            var monthlySalesQuery = _context.Orders
                .Where(o => o.Status == OrderStatus.Delivered)
                .AsQueryable();

            // Áp dụng bộ lọc thời gian
            if (filterStartDate.HasValue)
            {
                monthlySalesQuery = monthlySalesQuery.Where(o => o.OrderDate >= filterStartDate.Value);
            }
            if (filterEndDate.HasValue)
            {
                monthlySalesQuery = monthlySalesQuery.Where(o => o.OrderDate <= filterEndDate.Value);
            }

            // Grouping: Luôn nhóm theo tháng/năm trừ khi lọc theo Tuần (Week)
            // Nếu lọc theo Week, ta nhóm theo Ngày
            if (salesPeriod.ToLower() == "week")
            {
                var weeklySales = await monthlySalesQuery
                   .GroupBy(o => o.OrderDate.Date)
                   .Select(g => new
                   {
                       DateKey = g.Key,
                       Label = g.Key.ToString("dd/MM"),
                       Total = g.Sum(o => o.TotalAmount)
                   })
                   .OrderBy(x => x.DateKey)
                   .ToListAsync();

                // Gán vào biến đã khai báo
                revenueLabels = weeklySales.Select(x => x.Label).ToList();
                revenueData = weeklySales.Select(x => x.Total).ToList();
            }
            else
            {
                var monthlySales = await monthlySalesQuery
                   .GroupBy(o => new { o.OrderDate.Year, o.OrderDate.Month })
                   .Select(g => new
                   {
                       Year = g.Key.Year,
                       Month = g.Key.Month,
                       Total = g.Sum(o => o.TotalAmount),
                       OrderDateKey = g.Max(o => o.OrderDate)
                   })
                   .OrderBy(x => x.OrderDateKey)
                   .ToListAsync();

                // Gán vào biến đã khai báo
                revenueLabels = monthlySales.Select(x => $"{x.Month}/{x.Year}").ToList();
                revenueData = monthlySales.Select(x => x.Total).ToList();
            }


            // --- TÍNH TỔNG DOANH THU TOÀN BỘ LỊCH SỬ (cho chỉ số chính) ---
            var totalRevenueHistory = await _context.Orders
                .Where(o => o.Status == OrderStatus.Delivered)
                .SumAsync(o => (decimal?)o.TotalAmount) ?? 0;

            // --- DỮ LIỆU SẢN PHẨM THEO TIÊU CHÍ SẮP XẾP ---
            IQueryable<Product> productsQuery = _context.Products.Include(p => p.Category).AsQueryable();

            switch (productSort)
            {
                case "best_selling":
                    productsQuery = productsQuery
                        .Include(p => p.OrderDetails)
                        .OrderByDescending(p => p.OrderDetails.Sum(od => (int?)od.Quantity) ?? 0)
                        .Take(5); // Chỉ lấy top 5 bán chạy
                    ViewBag.ProductSortTitle = "Top 5 Sản phẩm Bán chạy nhất";
                    break;
                case "worst_selling":
                    productsQuery = productsQuery
                        .Include(p => p.OrderDetails)
                        .OrderBy(p => p.OrderDetails.Sum(od => (int?)od.Quantity) ?? 0)
                        .Take(5); // Chỉ lấy 5 sản phẩm bán ít nhất
                    ViewBag.ProductSortTitle = "Top 5 Sản phẩm Bán ít nhất";
                    break;
                case "newest":
                default:
                    // Dùng CreatedAt (Giả định Product model có thuộc tính CreatedAt)
                    productsQuery = productsQuery.OrderByDescending(p => p.CreatedAt).Take(5);
                    ViewBag.ProductSortTitle = "5 Sản phẩm Mới nhất";
                    break;
            }

            var productsData = await productsQuery.ToListAsync();

            // --- DỮ LIỆU KHÁCH HÀNG (TOP 5 GẦN ĐÂY) ---
            var latestCustomers = await _context.Customers
                .OrderByDescending(c => c.CreatedDate)
                .Take(5)
                .ToListAsync();

            // --- GỬI DỮ LIỆU SANG VIEW ---
            ViewBag.TotalProducts = totalProducts;
            ViewBag.TotalOrders = totalOrders;
            ViewBag.TotalRevenue = totalRevenueHistory; // Hoặc currentMonthRevenue nếu bạn muốn chỉ số thẻ là Tháng này
            ViewBag.TotalCustomers = totalCustomers;

            ViewBag.LatestOrders = latestOrders;
            ViewBag.ProductsData = productsData;
            ViewBag.LatestCustomers = latestCustomers;

            ViewBag.OrderStatusLabels = orderStatusStats
                .Select(s => statusMap.ContainsKey(s.Status) ? statusMap[s.Status] : s.Status.ToString())
                .ToList(); ViewBag.OrderStatusCounts = orderStatusStats.Select(s => (int)s.Count).ToList();

            // SỬ DỤNG BIẾN ĐÃ KHAI BÁO CỤC BỘ (revenueLabels, revenueData)
            ViewBag.SalesLabels = revenueLabels;
            ViewBag.SalesData = revenueData;
            ViewBag.SalesDataTitle = periodTitle; // Tiêu đề động
            ViewBag.ProductSort = productSort;
            ViewBag.SalesPeriod = salesPeriod; // Gửi lại tiêu chí lọc hiện tại

            return View();
        }

        // ... (Hàm ExportPdf giữ nguyên) ...
        [HttpGet]
        public async Task<IActionResult> ExportPdf(int? year, int? month, string period = "year")
        {
            // 1. CHUẨN BỊ DỮ LIỆU
            // Nếu không có năm được chọn, mặc định lấy năm hiện tại
            if (!year.HasValue) year = DateTime.Now.Year;

            var ordersQuery = _context.Orders.AsQueryable();
            var filterTitle = "";

            // List thống kê tháng (chỉ dùng cho báo cáo Năm)
            List<MonthlyStat> monthlyStats = new List<MonthlyStat>();

            // Biến kiểm tra có phải báo cáo theo tháng không để loại bỏ mục 'Chi tiết theo tháng' và 'Tồn kho'
            bool isMonthlyReport = false;

            // --- LOGIC LỌC (Chỉ còn Năm và Tháng) ---
            if (period == "month" && month.HasValue)
            {
                // Báo cáo theo Tháng
                ordersQuery = ordersQuery.Where(o => o.OrderDate.Year == year.Value && o.OrderDate.Month == month.Value);
                filterTitle = $"Báo cáo Doanh số Tháng {month.Value}/{year.Value}";
                isMonthlyReport = true;
            }
            else
            {
                // Mặc định: Báo cáo theo Năm (period == "year")
                ordersQuery = ordersQuery.Where(o => o.OrderDate.Year == year.Value);
                filterTitle = $"Báo cáo Doanh số Năm {year.Value}";

                // Tính toán chi tiết từng tháng cho bảng phụ (Chỉ khi là báo cáo Năm)
                var groupedData = await ordersQuery
                    .GroupBy(o => o.OrderDate.Month)
                    .Select(g => new
                    {
                        Month = g.Key,
                        Revenue = g.Sum(x => (decimal?)x.TotalAmount) ?? 0,
                        Count = g.Count()
                    })
                    .ToListAsync();

                // Điền dữ liệu cho đủ 12 tháng
                for (int i = 1; i <= 12; i++)
                {
                    var data = groupedData.FirstOrDefault(x => x.Month == i);
                    monthlyStats.Add(new MonthlyStat
                    {
                        Month = i,
                        Revenue = data?.Revenue ?? 0,
                        OrderCount = data?.Count ?? 0
                    });
                }
            }

            // Lấy các chỉ số tổng quan
            var totalRevenue = await ordersQuery.SumAsync(o => (decimal?)o.TotalAmount) ?? 0;
            var totalOrders = await ordersQuery.CountAsync();

            var totalProducts = await _context.Products.CountAsync();
            var totalCustomers = await _context.Customers.CountAsync();

            // Lấy danh sách đơn hàng chi tiết (Top 20 cho đầy đặn trang cho báo cáo năm, hoặc TẤT CẢ trong tháng cho báo cáo tháng)
            var latestOrdersQuery = ordersQuery
                .Include(o => o.Customer)
                .OrderByDescending(o => o.OrderDate);

            var latestOrders = isMonthlyReport
                ? await latestOrdersQuery.ToListAsync() // Lấy tất cả đơn hàng trong tháng
                : await latestOrdersQuery.Take(20).ToListAsync(); // Lấy 20 đơn hàng gần đây cho báo cáo năm

            var latestOrdersTitle = isMonthlyReport
                ? $"Danh sách đơn hàng trong Tháng {month.Value}/{year.Value}"
                : "Danh sách đơn hàng gần đây (Top 20)";


            // -------------------------------------------------------------
            // 🔥 BỔ SUNG LOGIC BÁO CÁO TỒN KHO (CHỈ CHẠY KHI LÀ BÁO CÁO NĂM)
            // -------------------------------------------------------------
            var inventoryReport = new List<ProductStat>();

            if (!isMonthlyReport)
            {
                var allProducts = await _context.Products
                    .OrderByDescending(p => p.Quantity)
                    .ToListAsync();

                var lowStockProducts = allProducts
                    .Where(p => p.Quantity < 10 && p.Quantity > 0)
                    .Select(p => new ProductStat
                    {
                        Id = p.Id,
                        Name = p.Name,
                        Quantity = p.Quantity,
                        Status = "Sắp hết"
                    })
                    .ToList();

                var outOfStockProducts = allProducts
                    .Where(p => p.Quantity == 0)
                    .Select(p => new ProductStat
                    {
                        Id = p.Id,
                        Name = p.Name,
                        Quantity = p.Quantity,
                        Status = "Hết hàng"
                    })
                    .ToList();

                var inStockProducts = allProducts
                    .Where(p => p.Quantity >= 10)
                    .Select(p => new ProductStat
                    {
                        Id = p.Id,
                        Name = p.Name,
                        Quantity = p.Quantity,
                        Status = "Còn hàng"
                    })
                    .ToList();

                // Gộp tất cả sản phẩm cần báo cáo (Hết hàng, Sắp hết, và Top 20 Còn hàng)
                inventoryReport.AddRange(outOfStockProducts);
                inventoryReport.AddRange(lowStockProducts);
                inventoryReport.AddRange(inStockProducts.Take(20)); // Chỉ lấy top 20 sản phẩm còn hàng
            }


            // 2. TẠO PDF (QuestPDF)
            var document = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Margin(40f);
                    page.DefaultTextStyle(x => x.FontSize(10).FontFamily("Arial"));

                    // --- HEADER ---
                    page.Header().Column(headerCol =>
                    {
                        headerCol.Item().Text("BÁO CÁO DOANH SỐ VÀ HOẠT ĐỘNG")
                            .FontSize(20).Bold().FontColor("#212121").AlignCenter();

                        headerCol.Item().Text(filterTitle)
                            .FontSize(14).Bold().FontColor("#757575").AlignCenter();

                        headerCol.Item().PaddingTop(5f).Text($"Ngày xuất: {DateTime.Now:dd/MM/yyyy HH:mm}")
                            .FontSize(10).AlignRight();

                        headerCol.Item().PaddingVertical(10f).LineHorizontal(1f).LineColor("#E0E0E0");
                    });

                    // --- CONTENT ---
                    page.Content().Column(col =>
                    {
                        // Helper Stats (Không icon)
                        void CreateStatCard(IContainer cardContainer, string title, string value, string colorCode)
                        {
                            cardContainer.Border(1f).BorderColor("#E0E0E0").Padding(10f).Column(cardCol =>
                            {
                                cardCol.Item().Text(title).FontSize(10).FontColor("#757575");
                                cardCol.Item().PaddingTop(5f).Text(value)
                                    .FontSize(16).Bold().FontColor(colorCode);
                            });
                        }

                        // 1. Tổng quan
                        col.Item().PaddingBottom(10f).Text("1. Tổng quan").FontSize(14).Bold().FontColor("#212121");

                        col.Item().Row(row =>
                        {
                            row.RelativeItem(1f).PaddingRight(5f).Column(c => CreateStatCard(c.Item(), "Doanh thu", $"{totalRevenue:N0}₫", "#2E7D32"));
                            row.RelativeItem(1f).PaddingHorizontal(5f).Column(c => CreateStatCard(c.Item(), "Đơn hàng", totalOrders.ToString("N0"), "#1565C0"));
                            row.RelativeItem(1f).PaddingHorizontal(5f).Column(c => CreateStatCard(c.Item(), "Sản phẩm", totalProducts.ToString("N0"), "#F9A825"));
                            row.RelativeItem(1f).PaddingLeft(5f).Column(c => CreateStatCard(c.Item(), "Khách hàng", totalCustomers.ToString("N0"), "#C62828"));
                        });

                        col.Item().PaddingVertical(15f);

                        // 2. Chi tiết theo tháng (CHỈ HIỆN KHI CHỌN BÁO CÁO NĂM)
                        string sectionNum = "2";
                        if (!isMonthlyReport && monthlyStats.Any())
                        {
                            col.Item().PaddingBottom(10f).Text($"2. Chi tiết doanh thu từng tháng ({year})").FontSize(14).Bold().FontColor("#212121");

                            col.Item().Table(table =>
                            {
                                table.ColumnsDefinition(columns =>
                                {
                                    columns.ConstantColumn(80f);
                                    columns.ConstantColumn(100f);
                                    columns.RelativeColumn();
                                });

                                table.Header(header =>
                                {
                                    header.Cell().Background("#EEEEEE").Padding(5f).Text("Tháng").Bold();
                                    header.Cell().Background("#EEEEEE").Padding(5f).Text("Số đơn hàng").Bold().AlignRight();
                                    header.Cell().Background("#EEEEEE").Padding(5f).Text("Doanh thu").Bold().AlignRight();
                                });

                                foreach (var stat in monthlyStats)
                                {
                                    table.Cell().BorderBottom(1f).BorderColor("#F5F5F5").Padding(5f).Text($"Tháng {stat.Month}");
                                    table.Cell().BorderBottom(1f).BorderColor("#F5F5F5").Padding(5f).Text(stat.OrderCount.ToString("N0")).AlignRight();
                                    table.Cell().BorderBottom(1f).BorderColor("#F5F5F5").Padding(5f).Text($"{stat.Revenue:N0}₫").Bold().AlignRight();
                                }

                                // Footer tổng bảng tháng
                                table.Footer(footer =>
                                {
                                    footer.Cell().Padding(5f).Text("Tổng cộng").Bold();
                                    footer.Cell().Padding(5f).Text(monthlyStats.Sum(x => x.OrderCount).ToString("N0")).Bold().AlignRight();
                                    footer.Cell().Padding(5f).Text($"{monthlyStats.Sum(x => x.Revenue):N0}₫").Bold().AlignRight();
                                });
                            });

                            col.Item().PaddingVertical(15f);
                            sectionNum = "3"; // Cập nhật số thứ tự mục tiếp theo
                        }

                        // -------------------------------------------------------------
                        // BÁO CÁO TỒN KHO (CHỈ HIỆN KHI CHỌN BÁO CÁO NĂM)
                        // -------------------------------------------------------------
                        if (!isMonthlyReport && inventoryReport.Any())
                        {
                            col.Item().PaddingBottom(10f).Text($"{sectionNum}. Tình trạng Tồn kho Sản phẩm (Top 20 Còn hàng + Sắp hết + Hết hàng)").FontSize(14).Bold().FontColor("#212121");

                            col.Item().Table(table =>
                            {
                                table.ColumnsDefinition(columns =>
                                {
                                    columns.ConstantColumn(50f); // Mã SP
                                    columns.RelativeColumn(3f); // Tên SP
                                    columns.ConstantColumn(70f); // Tồn kho
                                    columns.ConstantColumn(80f); // Trạng thái
                                });

                                table.Header(header =>
                                {
                                    header.Cell().Background("#EEEEEE").Padding(5f).Text("Mã SP").Bold();
                                    header.Cell().Background("#EEEEEE").Padding(5f).Text("Tên Sản phẩm").Bold();
                                    header.Cell().Background("#EEEEEE").Padding(5f).Text("Tồn kho").Bold().AlignCenter();
                                    header.Cell().Background("#EEEEEE").Padding(5f).Text("Trạng thái").Bold().AlignCenter();
                                });

                                foreach (var product in inventoryReport)
                                {
                                    string statusColor = product.Status switch
                                    {
                                        "Hết hàng" => "#C62828", // Đỏ đậm
                                        "Sắp hết" => "#F9A825", // Vàng đậm
                                        _ => "#2E7D32" // Xanh đậm (Còn hàng)
                                    };

                                    table.Cell().BorderBottom(1f).BorderColor("#F5F5F5").Padding(5f).Text(product.Id.ToString());
                                    table.Cell().BorderBottom(1f).BorderColor("#F5F5F5").Padding(5f).Text(product.Name);

                                    table.Cell().BorderBottom(1f).BorderColor("#F5F5F5").Padding(5f).AlignCenter()
                                        .Text(x =>
                                        {
                                            // 1. Kiểm tra Hết hàng
                                            if (product.Quantity == 0)
                                            {
                                                x.Span(product.Quantity.ToString("N0"))
                                                 .FontColor("#C62828").Bold();
                                            }
                                            // 2. Kiểm tra Sắp hết
                                            else if (product.Quantity < 10)
                                            {
                                                x.Span(product.Quantity.ToString("N0"))
                                                 .FontColor("#F9A825").Bold();
                                            }
                                            // 3. Còn hàng
                                            else
                                            {
                                                x.Span(product.Quantity.ToString("N0"))
                                                 .FontColor("#212121");
                                            }
                                        });

                                    table.Cell().BorderBottom(1f).BorderColor("#F5F5F5").Padding(5f).Text(product.Status).FontColor(statusColor).Bold().AlignCenter();
                                }
                            });

                            col.Item().PaddingVertical(15f);
                            sectionNum = (int.Parse(sectionNum) + 1).ToString(); // Cập nhật số thứ tự mục tiếp theo
                        }

                        // Danh sách đơn hàng (Cập nhật số thứ tự và tiêu đề theo logic báo cáo)
                        col.Item().PaddingBottom(10f).Text($"{sectionNum}. {latestOrdersTitle}").FontSize(14).Bold().FontColor("#212121");

                        col.Item().Table(table =>
                        {
                            table.ColumnsDefinition(columns =>
                            {
                                columns.RelativeColumn(1f);
                                columns.RelativeColumn(2f);
                                columns.RelativeColumn(1.5f);
                                columns.RelativeColumn(1.5f);
                                columns.RelativeColumn(2f);
                            });

                            table.Header(header =>
                            {
                                header.Cell().Background("#EEEEEE").Padding(5f).Text("Mã đơn").Bold();
                                header.Cell().Background("#EEEEEE").Padding(5f).Text("Khách hàng").Bold();
                                header.Cell().Background("#EEEEEE").Padding(5f).Text("Ngày đặt").Bold();
                                header.Cell().Background("#EEEEEE").Padding(5f).Text("Trạng thái").Bold().AlignCenter();
                                header.Cell().Background("#EEEEEE").Padding(5f).Text("Tổng tiền").Bold().AlignRight();
                            });

                            foreach (var order in latestOrders)
                            {
                                var statusColor = order.Status switch
                                {
                                    OrderStatus.Delivered => "#2E7D32",
                                    OrderStatus.Cancelled => "#C62828",
                                    _ => "#1565C0"
                                };
                                table.Cell().BorderBottom(1f).BorderColor("#F5F5F5").Padding(5f).Text(order.Id.ToString());
                                table.Cell().BorderBottom(1f).BorderColor("#F5F5F5").Padding(5f).Text(order.Customer?.FullName ?? "N/A");
                                table.Cell().BorderBottom(1f).BorderColor("#F5F5F5").Padding(5f).Text(order.OrderDate.ToString("dd/MM/yyyy"));
                                table.Cell().BorderBottom(1f).BorderColor("#F5F5F5").Padding(5f).Text(order.Status.ToString()).FontColor(statusColor).Bold().AlignCenter();
                                table.Cell().BorderBottom(1f).BorderColor("#F5F5F5").Padding(5f).Text($"{order.TotalAmount:N0}₫").AlignRight();
                            }
                        });
                    });

                    // --- FOOTER ---
                    page.Footer().AlignCenter().Text(x =>
                    {
                        x.Span("Trang ").FontSize(10);
                        x.CurrentPageNumber().FontSize(10);
                        x.Span(" / ").FontSize(10);
                        x.TotalPages().FontSize(10);
                    });
                });
            });

            using (var stream = new MemoryStream())
            {
                QuestPDF.Settings.EnableCaching = false;
                var fontPath = Path.Combine(Directory.GetCurrentDirectory(), "Fonts", "arial.ttf");
                if (System.IO.File.Exists(fontPath))
                    QuestPDF.Drawing.FontManager.RegisterFont(System.IO.File.OpenRead(fontPath));

                document.GeneratePdf(stream);
                stream.Position = 0;

                // Mở Preview trên tab mới
                return File(stream.ToArray(), "application/pdf");
            }
        }

        private class MonthlyStat
        {
            public int Month { get; set; }
            public decimal Revenue { get; set; }
            public int OrderCount { get; set; }
        }

        private class ProductStat
        {
            public int Id { get; set; }
            public string Name { get; set; }
            public int Quantity { get; set; }
            public string Status { get; set; } // "Hết hàng", "Sắp hết", "Còn hàng"
        }
    }
}