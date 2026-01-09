using FurnitureShared.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace FurnitureSalesSystem.Data
{
    public class AppDbInitializer
    {
        public static async Task SeedRolesAndAdminAsync(IServiceProvider serviceProvider)
        {
            var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = serviceProvider.GetRequiredService<UserManager<IdentityUser>>();
            var context = serviceProvider.GetRequiredService<ApplicationDbContext>();

            // 1. Xóa tất cả người dùng
            foreach (var user in userManager.Users.ToList())
            {
                await userManager.DeleteAsync(user);
            }

            // 2. Xóa tất cả role
            foreach (var role in roleManager.Roles.ToList())
            {
                await roleManager.DeleteAsync(role);
            }

            // 3. Tạo lại role
            string[] roles = { "Giám đốc", "Nhân viên kho", "Nhân viên bán hàng" };
            foreach (var role in roles)
            {
                if (!await roleManager.RoleExistsAsync(role))
                {
                    await roleManager.CreateAsync(new IdentityRole(role));
                }
            }

            // 4. Tạo admin (Giám đốc)
            var adminEmail = "admin@amlive.com";
            var adminUser = new IdentityUser
            {
                UserName = "giamdoc",
                Email = adminEmail,
                EmailConfirmed = true,
                LockoutEnabled = true
            };
            await userManager.CreateAsync(adminUser, "GiamDoc123@");
            await userManager.AddToRoleAsync(adminUser, "Giám đốc");

            // 6. Tạo warehouse (Nhân viên kho)
            var warehouseEmail = "warehouse@amlive.com";
            var warehouseUser = new IdentityUser
            {
                UserName = "kho",
                Email = warehouseEmail,
                EmailConfirmed = true,
                LockoutEnabled = true,
            };
            await userManager.CreateAsync(warehouseUser, "Kho123@");
            await userManager.AddToRoleAsync(warehouseUser, "Nhân viên kho");

            // 7. Tạo sell (Nhân viên bán hàng)
            var sellEmail = "sell@amlive.com";
            var sellUser = new IdentityUser
            {
                UserName = "banhang",
                Email = sellEmail,
                EmailConfirmed = true,
                LockoutEnabled = true,
            };
            await userManager.CreateAsync(sellUser, "BanHang123@");
            await userManager.AddToRoleAsync(sellUser, "Nhân viên bán hàng");
        }

        public static async Task ResetDatabase(ApplicationDbContext context)
        {
            // Xóa tất cả dữ liệu
            await context.Database.ExecuteSqlRawAsync("DELETE FROM [OrderDetails]");
            await context.Database.ExecuteSqlRawAsync("DELETE FROM [Orders]");
            await context.Database.ExecuteSqlRawAsync("DELETE FROM [Products]");
            await context.Database.ExecuteSqlRawAsync("DELETE FROM [Customers]");

            // Đặt lại Identity Seed cho ID về 1 (Chỉ áp dụng cho SQL Server)
            // Nếu bạn dùng SQLite hoặc PostgreSQL, lệnh sẽ khác (ví dụ: DELETE FROM sqlite_sequence WHERE name='TableName';)

            // 🔥 LỆNH T-SQL ĐẶT LẠI IDENTITY (SQL Server) 🔥
            await context.Database.ExecuteSqlRawAsync("DBCC CHECKIDENT ('OrderDetails', RESEED, 0)");
            await context.Database.ExecuteSqlRawAsync("DBCC CHECKIDENT ('Orders', RESEED, 0)");
            await context.Database.ExecuteSqlRawAsync("DBCC CHECKIDENT ('Products', RESEED, 0)");
            await context.Database.ExecuteSqlRawAsync("DBCC CHECKIDENT ('Customers', RESEED, 0)");

            await context.SaveChangesAsync();
        }
        public static async Task SeedCategoriesAsync(ApplicationDbContext context)
        {
            if (!context.Categories.Any())
            {
                context.Categories.AddRange(
                    new Category { Name = "Bàn trà" },
                    new Category { Name = "Bàn ăn" },
                    new Category { Name = "Bàn làm việc" },
                    new Category { Name = "Bàn trang trí" },
                    new Category { Name = "Bàn trang điểm" },
                    new Category { Name = "Ghế sofa" },
                    new Category { Name = "Ghế trang trí" },
                    new Category { Name = "Tủ quần áo" },
                    new Category { Name = "Tủ kệ trang trí" },
                    new Category { Name = "Kệ sách" },
                    new Category { Name = "Giường ngủ" },
                    new Category { Name = "Kệ tivi" },
                    new Category { Name = "Đèn trang trí" },
                    new Category { Name = "Tủ giày" }
                );
                await context.SaveChangesAsync();
            }
        }

        public static async Task SeedProductsAsync(ApplicationDbContext context)
        {
            if (context.Products.Any())
            {
                context.Products.RemoveRange(context.Products);
                await context.SaveChangesAsync();
            }
            var products = new List<Product>
            {
                new Product { Name = "Bàn trà hình Ovan 2 tầng", Price = 399000, Quantity = 5, CategoryId = 1, Image = "/images/products/AL001.png", Description = "Bàn trà có thiết kế hình oval với hai tầng riêng biệt, tối ưu hóa không gian sử dụng. Khung và mặt bàn được làm từ gỗ công nghiệp phủ veneer màu nâu ấm, mang lại độ bền và khả năng chống trầy xước nhất định. Chiều cao tiêu chuẩn phù hợp với sofa. Tầng dưới rộng rãi lý tưởng để cất trữ sách báo, khay hoặc đồ dùng cá nhân, giúp duy trì sự gọn gàng cho phòng khách." },
                new Product { Name = "Bàn sofa gỗ nhỏ có hộc để đồ", Price = 4500000, Quantity = 12, CategoryId = 1, Image = "/images/products/AL002.png", Description = "Bàn sofa có hình dáng tròn, kết hợp giữa phong cách tối giản và chức năng lưu trữ thông minh. Chất liệu gỗ sáng màu tự nhiên, đứng trên các chân gỗ mảnh dẻ. Điểm nhấn chính là hộc lưu trữ ẩn nằm dưới mặt bàn, với cơ chế trượt hoặc xoay để dễ dàng tiếp cận. Hộc kín đáo này là giải pháp hiệu quả để cất giữ các vật dụng nhỏ, giữ cho bề mặt bàn luôn thông thoáng. Thiết kế vừa mang tính trang trí vừa thực dụng." },
                new Product { Name = "Bàn trà đạo bệt kiểu Nhật", Price = 1455000, Quantity = 20, CategoryId = 1, Image = "/images/products/AL003.jpg", Description = "Bàn trà bệt kiểu Nhật có hình chữ nhật, đặc trưng bởi chiều cao thấp và thiết kế vuông vức, thích hợp cho không gian sinh hoạt ngồi bệt. Bàn được chế tác từ gỗ cứng, thể hiện độ chắc chắn và tính thẩm mỹ cao qua các đường vân gỗ. Thiết kế tạo nên một không gian ấm cúng, phù hợp cho các hoạt động truyền thống như thưởng trà đạo hoặc làm bàn ăn nhẹ kiểu Nhật Bản." },
                new Product { Name = "Bộ bàn ăn 4 ghế gỗ sồi cổ điển", Price = 13200000, Quantity = 18, CategoryId = 2, Image = "/images/products/AL004.jpeg", Description = "Bộ bàn ăn mang phong cách Farmhouse hiện đại, tập trung vào vật liệu tự nhiên. Bàn ăn có mặt hình oval, làm từ gỗ tự nhiên sáng màu. Điểm nhấn là phần chân bàn được ốp mây đan thủ công, tạo cảm giác mộc mạc và tinh tế. Ghế đi kèm là loại ghế sừng trâu với khung gỗ chắc chắn và đệm ngồi đan từ dây cói, mang lại cảm giác thoải mái và thoáng mát. Bộ sản phẩm phù hợp cho những không gian yêu thích sự tự nhiên, thủ công và thẩm mỹ cao." },
                new Product { Name = "Bàn ăn đá Ceramic sang trọng", Price = 2250000, Quantity = 13, CategoryId = 2, Image = "/images/products/AL005.jpg", Description = "Bàn ăn có mặt bàn làm từ đá Ceramic cao cấp, bề mặt trơn bóng và chịu nhiệt tốt, với họa tiết vân đá cẩm thạch màu be/hồng nhạt, mang lại vẻ ngoài hiện đại và sang trọng. Hình dáng mặt bàn chữ nhật hoặc lục giác với các góc bo tròn tinh tế. Chân bàn bằng sơn tĩnh điện màu đen, thiết kế thon gọn tạo sự tương phản mạnh mẽ với mặt đá. Kích thước bàn đủ lớn, phù hợp cho 6 đến 8 người, là điểm nhấn nổi bật cho phòng ăn cao cấp." },
                new Product { Name = "Bàn ăn thông minh gấp gọn", Price = 915000, Quantity = 18, CategoryId = 2, Image = "/images/products/AL006.jpg", Description = "Bàn ăn được thiết kế để tối ưu hóa không gian với tính năng gấp gọn linh hoạt. Khung bàn làm từ kim loại sơn tĩnh điện, đảm bảo độ chắc chắn khi sử dụng. Mặt bàn làm từ gỗ công nghiệp phủ melamine màu trắng kem, có khả năng chống ẩm và chống xước. Bàn có thể được gập phẳng áp sát tường khi không sử dụng, biến đổi từ một chiếc bàn nhỏ phục vụ 1-2 người thành một mặt bàn trang trí gọn gàng." },
                new Product { Name = "Bộ bàn ăn tròn và 4 ghế sừng trâu", Price = 5200000, Quantity = 10, CategoryId = 2, Image = "/images/products/AL007.jpg", Description = "Bàn ăn hình tròn được làm từ gỗ sồi có tông màu nâu trầm ấm, nổi bật với thiết kế chân trụ cách điệu, tạo sự vững chãi và độc đáo. Mặt bàn có đường kính vừa phải, lý tưởng cho gia đình 4 người. Ghế đi kèm có khung gỗ đồng bộ, với lưng tựa cong mềm mại và đệm ngồi bọc simili màu đen, mang lại cảm giác cổ điển, sang trọng và thoải mái. Bộ sản phẩm phù hợp cho không gian phòng ăn ấm cúng, có diện tích vừa và nhỏ." },
                new Product { Name = "Bàn làm việc có ngăn kéo tủ", Price = 2800000, Quantity = 11, CategoryId = 3, Image = "/images/products/AL008.jpg", Description = "Bàn làm việc hình chữ nhật, có thiết kế khung liền khối và viền mặt bàn nhô cao. Bàn được làm từ gỗ công nghiệp với màu nâu sẫm. Điểm nổi bật là khối tủ phụ tích hợp ở một bên, bao gồm một khoang chứa đồ mở phía trên và hai ngăn kéo đóng/mở tiện lợi phía dưới. Thiết kế giúp tối ưu hóa không gian lưu trữ và sắp xếp tài liệu, tạo khu vực làm việc gọn gàng." },
                new Product { Name = "Bàn làm việc chữ L gỗ sồi", Price = 6800000, Quantity = 7, CategoryId = 3, Image = "/images/products/AL009.png", Description = "Bàn làm việc có hình dáng chữ L, được thiết kế để tận dụng tối đa không gian góc. Bàn được chế tác từ gỗ sồi tự nhiên với tông màu vàng sáng tự nhiên. Mặt bàn và các góc được bo tròn mềm mại, chân bàn thon gọn có thêm chi tiết bọc đồng hoặc kim loại ở cuối chân, tăng tính thẩm mỹ và độ bền. Thiết kế chữ L cung cấp một diện tích làm việc rộng rãi và hai khu vực chức năng riêng biệt." },
                new Product { Name = "Bàn làm việc di động điều chỉnh độ cao", Price = 2400000, Quantity = 9, CategoryId = 3, Image = "/images/products/AL010.jpg", Description = "Đây là loại bàn làm việc đứng di động, có khả năng điều chỉnh độ cao linh hoạt thông qua cơ chế nâng hạ cơ học hoặc điện. Khung bàn làm từ thép sơn tĩnh điện màu trắng, chắc chắn, với đế chân hình chữ T tạo sự ổn định. Mặt bàn nhỏ gọn, lý tưởng để đặt máy tính xách tay hoặc máy tính bảng. Bàn còn được trang bị thêm phụ kiện tiện ích như giá treo cốc, phù hợp sử dụng tại nhà hoặc văn phòng với nhu cầu thay đổi tư thế làm việc thường xuyên." },
                new Product { Name = "Bàn làm việc kết hợp giá sách", Price = 1950000, Quantity = 9, CategoryId = 3, Image = "/images/products/AL011.jpg", Description = "Bàn làm việc tích hợp giải pháp lưu trữ toàn diện, phù hợp cho không gian làm việc và học tập. Bàn có mặt bàn rộng rãi, kèm theo giá sách đứng cao ở một bên và các ngăn kệ mở ở chân bàn đối diện. Phần giá sách thường có các ngăn kệ mở và tủ nhỏ có ngăn kéo hoặc cánh cửa. Sự kết hợp giữa vân gỗ màu sáng và màu trắng giúp thiết kế hiện đại và sáng sủa, cung cấp không gian lý tưởng để lưu trữ sách vở và tài liệu." },
                new Product { Name = "Bàn làm việc gỗ", Price = 780000, Quantity = 9, CategoryId = 3, Image = "/images/products/AL012.jpg", Description = "Bàn làm việc đơn giản, thiết kế theo phong cách tối giản. Bàn được làm từ gỗ tự nhiên cao cấp có tông màu nâu đậm. Điểm nhấn là hệ thống ngăn kéo mỏng được tích hợp ngay dưới mặt bàn, cung cấp không gian cất giữ vật dụng nhỏ gọn mà không làm ảnh hưởng đến sự thanh thoát của thiết kế. Chân bàn thon và vát nhẹ, tạo vẻ ngoài nhẹ nhàng, phù hợp cho những người yêu thích sự đơn giản và tinh tế." },
                new Product { Name = "Bộ đôi bàn trà Reno nhám", Price = 6900000, Quantity = 20, CategoryId = 1, Image = "/images/products/AL013.jpg", Description = "Bộ bàn trà gồm hai chiếc có kích thước và chiều cao khác nhau, có thể xếp chồng hoặc tách rời tùy ý. Mặt bàn có hình dáng giọt nước hoặc hạt đậu độc đáo. Mặt lớn sử dụng chất liệu đá Ceramic có bề mặt nhám mờ, mặt nhỏ là MDF phủ sơn mờ. Chân bàn là trụ tròn lớn, được thiết kế với các đường vân hoặc sọc dọc, tạo sự khác biệt và hiện đại. Sự kết hợp màu sắc tương phản và hình dáng mềm mại mang lại tính thẩm mỹ cao cho không gian phòng khách." },
                new Product { Name = "Bàn trà gỗ cao cấp", Price = 2000000, Quantity = 12, CategoryId = 1, Image = "/images/products/AL014.jpg", Description = "Bàn trà hình chữ nhật với thiết kế hai tầng đơn giản và chắc chắn. Khung và mặt bàn được làm hoàn toàn từ gỗ tự nhiên với tông màu nâu đỏ ấm áp và đường vân gỗ rõ nét. Mặt bàn trên dùng để bày trí, trong khi tầng dưới là không gian lưu trữ mở rộng. Tầng dưới có thiết kế dạng nan gỗ, không chỉ giúp thoáng khí mà còn là điểm nhấn trang trí độc đáo." },
                new Product { Name = "Bàn tab gỗ đầu giường có ngăn kéo", Price = 2890000, Quantity = 15, CategoryId = 4, Image = "/images/products/AL015.png", Description = "Bàn tab (tủ đầu giường) có hình khối vuông vắn, được làm từ gỗ óc chó với tông màu nâu sẫm. Thiết kế tích hợp hai ngăn kéo lớn xếp chồng lên nhau, cung cấp không gian lưu trữ kín đáo cho vật dụng cá nhân. Ngăn kéo được thiết kế không tay nắm có rãnh nhỏ tinh tế. Bàn đứng trên bốn chân gỗ vát nhẹ theo phong cách giữa thế kỷ, mang lại sự chắc chắn và vẻ đẹp hiện đại, tối giản." },
                new Product { Name = "Bàn console trang trí gỗ cao cấp", Price = 6500000, Quantity = 12, CategoryId = 4, Image = "/images/products/AL016.jpg", Description = "Bàn console được thiết kế để đặt áp tường, có kiểu dáng cong nhẹ ở mặt trước, phù hợp với phong cách Á Đông. Bàn được chế tác từ gỗ cứng với sự chú trọng vào độ hoàn thiện. Mặt bàn có viền nhô cao ở hai bên để giữ đồ trang trí không bị rơi. Chân bàn là khung gỗ hình chữ U, liên kết với một tấm panel trang trí có các khe sọc dọc ở giữa, tạo nên vẻ cổ điển, trang nghiêm và vững chãi." },
                new Product { Name = "Bàn trang trí tròn mặt đá", Price = 4200000, Quantity = 5, CategoryId = 4, Image = "/images/products/AL017.jpg", Description = "Bàn trang trí có hình dáng tròn, kết hợp hài hòa giữa chất liệu và kim loại. Mặt bàn trên và mặt bàn dưới đều là đá nhân tạo vân cẩm thạch trắng. Khung và chân bàn được làm từ thép không gỉ mạ vàng, tạo nên sự sang trọng và nổi bật. Thiết kế hai tầng giúp tăng không gian trưng bày và lưu trữ, phù hợp để đặt cạnh sofa hoặc ở góc phòng." },
                new Product { Name = "Bàn console trang trí chân inox mạ vàng", Price = 3800000, Quantity = 14, CategoryId = 4, Image = "/images/products/AL018.jpg", Description = "Bàn console được thiết kế theo phong cách hiện đại, tối giản nhưng cao cấp. Mặt bàn hình hộp chữ nhật mỏng, làm từ gỗ công nghiệp sơn bóng màu đen, tích hợp ngăn kéo không tay nắm. Khung và chân bàn là điểm nhấn chính, được cấu tạo từ các thanh kim loại inox mạ màu vàng, tạo hình học lồng vào nhau. Sản phẩm là vật trang trí lý tưởng cho khu vực hành lang, sảnh hoặc phòng khách." },
                new Product { Name = "Bàn trang điểm kèm gương và ngăn kéo", Price = 3500000, Quantity = 14, CategoryId = 5, Image = "/images/products/AL019.jpg", Description = "Bàn trang điểm có thiết kế hiện đại, cao cấp với bàn chính có mặt kính cường lực màu tối và nhiều ngăn kéo. Thân bàn thường làm bằng gỗ công nghiệp sơn màu xám hoặc màu trung tính, có họa tiết nổi bật ở mặt ngăn kéo. Bàn được trang bị gương tròn có viền đèn LED tích hợp. Tủ phụ rời đi kèm thường có tính năng sạc không dây và cung cấp không gian lưu trữ lớn." },
                new Product { Name = "Bàn trang điểm mini bọc da màu hồng", Price = 3800000, Quantity = 17, CategoryId = 5, Image = "/images/products/AL020.webp", Description = "Bàn trang điểm mini có kiểu dáng nhỏ gọn, đáng yêu, với tông màu hồng pastel chủ đạo. Mặt bàn làm bằng kính cường lực màu đen, tương phản với thân bàn được bo cong mềm mại. Gương trang điểm đi kèm có hình dáng uốn lượn độc đáo và tích hợp đèn LED. Bàn có cấu trúc module với một tủ bàn chính và một tủ ngăn kéo rời, giúp dễ dàng bố trí. Sản phẩm phù hợp cho các không gian nhỏ và người dùng yêu thích phong cách ngọt ngào." },
                new Product { Name = "Bàn trang điểm gỗ sồi nhám", Price = 4200000, Quantity = 14, CategoryId = 5, Image = "/images/products/AL021.jpg", Description = "Bàn trang điểm được làm hoàn toàn từ gỗ sồi tự nhiên với bề mặt hoàn thiện nhám mờ, nổi bật đường vân gỗ. Thiết kế tập trung vào sự đa năng: một phần mặt bàn có thể lật mở, bên dưới là gương và các ngăn chia ô để đựng mỹ phẩm, khi đóng lại sẽ thành mặt bàn làm việc thông thường. Bàn có nhiều ngăn kéo kín đáo và các góc được bo tròn, mang lại cảm giác tự nhiên, chắc chắn và tinh tế." },
                new Product { Name = "Bàn trang điểm treo tường", Price = 1300000, Quantity = 15, CategoryId = 5, Image = "/images/products/AL022.png", Description = "Bàn trang điểm được thiết kế kiểu treo tường, giúp tiết kiệm diện tích sàn tối đa. Bàn có cấu tạo là một khối hộp chữ nhật duy nhất, với một ngăn kéo lớn không tay nắm. Chất liệu là gỗ công nghiệp màu sáng kết hợp với mặt ngăn kéo màu trắng. Bàn được lắp cố định vào tường, tạo nên vẻ ngoài tối giản, hiện đại và gọn gàng, phù hợp cho phòng ngủ nhỏ." },
                new Product { Name = "Bàn trang điểm mini", Price = 2200000, Quantity = 7, CategoryId = 5, Image = "/images/products/AL023.jpg", Description = "Bàn trang điểm có kích thước nhỏ gọn, thiết kế theo phong cách hiện đại hoặc tân cổ điển. Mặt bàn hình hộp, được sơn bóng màu trắng và tích hợp các ngăn kéo mỏng. Khung và chân bàn là điểm nhấn, được làm từ kim loại mạ vàng với các đường cong uốn lượn. Gương tròn để bàn có viền kim loại đồng bộ. Sản phẩm này cung cấp chức năng trang điểm đầy đủ trong một thiết kế nhỏ gọn và duyên dáng." },
                new Product { Name = "Ghế sofa đơn xám nhạt", Price = 1290000, Quantity = 13, CategoryId = 6, Image = "/images/products/AL024.jpg", Description = "Ghế sofa băng đơn có thiết kế bo tròn mềm mại và lưng ghế đệm dày, mang phong cách Scandinavian. Ghế được bọc bằng vải bố hoặc vải dệt cao cấp, tông màu xám nhạt trung tính. Lưng ghế có các nút nhấn tạo điểm nhấn. Chân ghế làm từ gỗ tự nhiên màu sáng, thiết kế thon và nghiêng nhẹ. Ghế cung cấp chỗ ngồi thoải mái, phù hợp cho phòng khách nhỏ, phòng ngủ hoặc khu vực đọc sách." },
                new Product { Name = "Ghế sofa băng dài", Price = 5500000, Quantity = 18, CategoryId = 6, Image = "/images/products/AL025.jpg", Description = "Ghế sofa băng dài có thiết kế hiện đại giữa thế kỷ. Ghế có phần lưng và tay vịn cong nhẹ, tạo sự ôm sát và thoải mái. Phần đệm ngồi và tựa lưng bọc bằng vải dệt dày dặn, tông màu xanh navy nổi bật. Điểm đặc trưng là phần khung gỗ lộ ra ở phía dưới, nâng đỡ toàn bộ ghế, và chân ghế gỗ vát nghiêng." },
                new Product { Name = "Ghế sofa bọc vải nhung", Price = 8800000, Quantity = 10, CategoryId = 6, Image = "/images/products/AL026.jpg", Description = "Ghế sofa băng dài với phong cách sang trọng và cổ điển. Ghế được bọc bằng vải nhung có màu xanh rêu, tạo bề mặt mềm mại và phản chiếu ánh sáng. Lưng ghế có thiết kế chần sọc dọc, tăng tính thẩm mỹ và độ phồng. Khung ghế được nâng đỡ bởi một đế gỗ mỏng và các chân kim loại mạ vàng đồng, mang lại vẻ ngoài tinh tế và lộng lẫy." },
                new Product { Name = "Bộ ghế sofa bí ngô", Price = 6000000, Quantity = 16, CategoryId = 6, Image = "/images/products/AL027.jpg", Description = "Ghế sofa đơn có hình dáng tròn, độc đáo, lấy cảm hứng từ hình dáng quả bí ngô, mang phong cách hiện đại và Funky. Ghế được bọc bằng chất liệu vải lông cừu màu trắng kem, tạo cảm giác mềm mại và ấm cúng. Cấu trúc ghế liền khối, không có chân lộ ra ngoài, với các rãnh đệm dọc tạo thành các múi tròn. Sản phẩm đi kèm một đôn nhỏ hình dáng tương tự, phù hợp cho không gian thư giãn cá nhân hoặc phòng khách cần điểm nhấn độc đáo." },
                new Product { Name = "Ghế bập bênh nằm thư giãn", Price = 280000, Quantity = 10, CategoryId = 7, Image = "/images/products/AL028.jpeg", Description = "Ghế bập bênh được thiết kế để thư giãn với phần đệm ngồi và tựa lưng dày, rộng rãi, tạo cảm giác ôm trọn cơ thể. Phần đệm bọc vải, có các nút nhấn trang trí. Khung ghế bên dưới là sự kết hợp giữa kim loại và hai thanh ván gỗ cong, cho phép ghế chuyển động bập bênh nhẹ nhàng. Thiết kế cung cấp trải nghiệm thư giãn thoải mái, lý tưởng cho góc đọc sách hoặc phòng khách." },
                new Product { Name = "Ghế đôn chibi decor phòng ngủ", Price = 190000, Quantity = 8, CategoryId = 7, Image = "/images/products/AL029.jpg", Description = "Ghế đôn thấp có kiểu dáng độc đáo, khối tròn, mang tính trang trí cao. Phần ngồi và tựa lưng đều được bọc bằng chất liệu vải lông cừu màu trắng gạo, tạo vẻ ngoài mềm mại và đáng yêu. Tựa lưng có hình dáng ống tròn lớn. Ghế đứng trên khung gỗ chắc chắn, phù hợp làm điểm nhấn decor trong phòng ngủ, studio hoặc góc thư giãn." },
                new Product { Name = "Ghế đẩu mini có kệ ở dưới", Price = 220000, Quantity = 18, CategoryId = 7, Image = "/images/products/AL030.jpg", Description = "Ghế đẩu có kích thước nhỏ gọn, được làm hoàn toàn từ gỗ sồi tự nhiên với màu sáng. Mặt ghế thiết kế dạng nan gỗ, cong nhẹ, giúp thoát nước và thoáng khí tốt. Đặc điểm nổi bật là kệ chứa đồ nhỏ nằm ở chân ghế, cũng được làm bằng nan gỗ, tiện lợi cho việc đặt các vật dụng. Ghế đẩu này có thể sử dụng đa năng trong phòng tắm, phòng xông hơi, hoặc làm ghế phụ/kệ trang trí." },
                new Product { Name = "Tủ quần áo cánh kinh hiện đại", Price = 4290000, Quantity = 9, CategoryId = 8, Image = "/images/products/AL031.jpg" , Description = "Tủ quần áo có thiết kế kịch trần, kết hợp nhiều khoang chức năng. Tủ được làm bằng gỗ công nghiệp với tông màu trắng kem. Đặc điểm nổi bật là phần trung tâm sử dụng cánh lùa kính trà có viền kim loại mạ vàng. Bên trong tủ được lắp đặt đèn LED, tạo hiệu ứng trưng bày sang trọng. Tủ tích hợp thêm khối kệ mở và ngăn kéo ở bên cạnh, tối ưu hóa lưu trữ và trưng bày đồ trang trí."},
                new Product { Name = "Tủ quần áo kính đen mờ khung nhôm gỗ", Price = 3990000, Quantity = 17, CategoryId = 8, Image = "/images/products/AL032.jpg", Description = "Tủ quần áo có kích thước lớn, thiết kế âm tường hoặc kịch trần, mang phong cách tối giản và sang trọng. Tủ sử dụng hệ thống cánh mở bằng kính trà màu đen mờ, viền khung nhôm màu đen, tạo vẻ ngoài đồng nhất và hiện đại. Bên trong tủ được chia thành nhiều khoang nhỏ, tích hợp đèn LED, kệ trưng bày cho giày dép, túi xách và các thanh treo đồ. Thiết kế tạo cảm giác như một phòng thay đồ thu nhỏ." },
                new Product { Name = "Tủ quần áo gỗ 2 cánh", Price = 2800000, Quantity = 15, CategoryId = 8, Image = "/images/products/AL033.png", Description = "Tủ quần áo đứng, có kích thước vừa phải, với thiết kế hai cánh mở đơn giản. Tủ được làm từ gỗ MDF phủ veneer vân gỗ nâu đậm, mang lại vẻ ngoài hiện đại và ấm áp. Bên trong tủ được chia làm hai buồng chính: một bên có thanh treo đồ dài, một bên có thanh treo ngắn và các kệ để đồ gấp gọn. Tủ có thiết kế không tay nắm hoặc tay nắm dài tối giản, phù hợp cho phòng ngủ cần sự gọn gàng." },
                new Product { Name = "Tủ quần áo 2 cánh gỗ sồi", Price = 2560000, Quantity = 9, CategoryId = 8, Image = "/images/products/AL034.jpg" , Description = "Tủ quần áo đứng, hai cánh mở, có kích thước tiêu chuẩn, phù hợp cho phòng ngủ nhỏ hoặc phòng trẻ em. Tủ được làm từ gỗ công nghiệp với màu vân gỗ sồi sáng, mang lại vẻ ngoài thân thiện và gần gũi. Phần thân tủ phía dưới tích hợp thêm một ngăn kéo lớn, cung cấp không gian lưu trữ bổ sung. Tủ sử dụng tay nắm kim loại sáng màu hoặc trắng, tạo sự tương phản nhẹ nhàng."},
                new Product { Name = "Kệ tủ gỗ trang trí 5 tầng", Price = 5200000, Quantity = 15, CategoryId = 9, Image = "/images/products/AL035.jpg", Description = "Kệ tủ đứng, có thiết kế khung gỗ lớn, mang phong cách hiện đại giữa thế kỷ. Kệ được làm từ gỗ công nghiệp cao cấp với tông màu nâu đậm. Cấu trúc kệ chia thành nhiều khoang không đối xứng, tạo nên một bố cục trang trí độc đáo. Kệ tích hợp thêm ngăn kéo kín đáo và khoang tủ nhỏ có cửa lật, kết hợp chức năng trưng bày và lưu trữ kín. Chân kệ thấp, vát nhẹ, tạo sự thanh thoát." },
                new Product { Name = "Kệ tủ trang trí phòng khách gỗ cao su", Price = 3800000, Quantity = 6, CategoryId = 9, Image = "/images/products/AL036.jpg", Description = "Kệ tủ đứng, thiết kế theo phong cách tối giản hiện đại. Khung kệ làm bằng kim loại sơn tĩnh điện màu đen tạo sự chắc chắn và mạnh mẽ. Các đợt kệ làm bằng gỗ tự nhiên màu sáng. Phần kệ mở được chia thành các khoang hình học độc đáo, bao gồm cả các khối kệ xếp lệch. Phần dưới cùng tích hợp hai ngăn kéo có tay nắm kim loại, cung cấp không gian lưu trữ kín." },
                new Product { Name = "Kệ gỗ trang trí tích hợp ngăn kéo", Price = 3580000, Quantity = 7, CategoryId = 9, Image = "/images/products/AL037.jpg", Description = "Kệ tủ đứng, làm hoàn toàn từ gỗ cao su ghép thanh với tông màu sáng tự nhiên. Kệ có thiết kế chia đôi chức năng: phần trên là các ngăn kệ mở với độ cao khác nhau, lý tưởng để trưng bày sách, đồ trang trí, và cây xanh. Phần dưới tích hợp hai ngăn kéo lớn với tay nắm tròn bằng gỗ, cung cấp không gian lưu trữ đồ dùng lớn hơn. Thiết kế kết hợp vẻ đẹp mộc mộc của gỗ với tính tiện dụng cao." },
                new Product { Name = "Kệ sách góc tường vuông 5 tầng", Price = 790000, Quantity = 8, CategoryId = 10, Image = "/images/products/AL038.jpg", Description = "Kệ sách treo tường, có thiết kế hình học zigzag độc đáo, giúp tận dụng không gian góc tường. Kệ được làm từ gỗ công nghiệp với bề mặt phủ melamine vân gỗ sáng màu. Cấu trúc kệ không có lưng và hông, tạo cảm giác mở và hiện đại. Kệ sách được dùng chủ yếu làm kệ trang trí, trưng bày vật phẩm nhỏ, cây cảnh và một lượng sách vừa phải, lý tưởng cho phòng khách hoặc phòng ngủ có diện tích nhỏ." },
                new Product { Name = "Kệ sách treo góc 4 tầng trang trí", Price = 460000, Quantity = 7, CategoryId = 10, Image = "/images/products/AL039.jpg", Description = "Kệ sách đứng độc lập hoặc có thể kê sát tường, có thiết kế hình hộp chữ nhật đơn giản, mang phong cách tối giản. Kệ được làm hoàn toàn bằng gỗ cao su tự nhiên. Cấu trúc kệ có 3 tầng/khoang mở đều nhau, cung cấp không gian lưu trữ rộng rãi cho sách và đồ trang trí. Thiết kế không có chân hoặc chân rất thấp, tạo khối chắc chắn." },
                new Product { Name = "Kệ sách đứng 6 tầng gỗ khung sắt", Price = 1270000, Quantity = 14, CategoryId = 10, Image = "/images/products/AL040.jpg", Description = "Kệ sách đứng cao, thiết kế theo phong cách công nghiệp với sự kết hợp giữa khung kim loại và gỗ. Khung kệ làm bằng sắt hộp sơn tĩnh điện màu đen. Các đợt kệ làm bằng gỗ công nghiệp có vân gỗ sáng hoặc trung tính. Thiết kế kệ mở hoàn toàn này cung cấp không gian trưng bày lớn, tạo cảm giác thoáng đãng và là điểm nhấn hiện đại cho phòng khách hoặc văn phòng." },
                new Product { Name = "Kệ sách đứng hình cây gỗ cao su", Price = 2750000, Quantity = 10, CategoryId = 10, Image = "/images/products/AL041.jpg", Description = "Kệ sách đứng độc đáo với thiết kế mô phỏng hình dáng cây. Kệ được làm từ gỗ công nghiệp cao cấp, với tông màu nâu đậm. Các đợt kệ được sắp xếp theo hình xương cá đối xứng, tạo ra các góc nghiêng để đặt sách, tối ưu hóa không gian. Phần chân kệ là một khối hộp chữ nhật, có thể dùng để đựng đồ lớn hoặc trưng bày vật phẩm. Thiết kế là một món đồ decor nghệ thuật cho không gian."},
                new Product { Name = "Kệ sách để bàn 2 tầng có ngăn kéo", Price = 890000, Quantity = 9, CategoryId = 10, Image = "/images/products/AL042.jpg", Description = "Kệ sách mini, được thiết kế để đặt trực tiếp trên bàn làm việc hoặc bàn học. Kệ có cấu trúc nhỏ gọn với hai tầng kệ mở chia làm nhiều khoang nhỏ không đối xứng. Kệ được làm từ gỗ công nghiệp vân gỗ sáng màu, còn tích hợp một ngăn kéo nhỏ có tay nắm tròn, giúp lưu trữ các vật dụng cá nhân. Kệ sách giúp sắp xếp góc làm việc gọn gàng và khoa học." },
                new Product { Name = "Giường ngủ tích hợp ngăn kéo và kệ", Price = 1850000, Quantity = 20, CategoryId = 11, Image = "/images/products/AL043.jpg", Description = "Giường ngủ có thiết kế hiện đại, tích hợp nhiều chức năng lưu trữ. Thân giường được làm bằng gỗ công nghiệp vân gỗ sáng màu. Điểm nổi bật là ngăn kéo lớn được đặt dưới gầm giường, tối đa hóa không gian cất giữ chăn màn và quần áo. Đầu giường được thiết kế thêm các khoang kệ mở và hộc để đồ nhỏ, tiện lợi cho việc đặt sách, đồng hồ hoặc đồ trang trí. Đầu giường có thể được bọc thêm lớp đệm mút hoặc vải." },
                new Product { Name = "Giường ngủ thấp gỗ hiện đại", Price = 3600000, Quantity = 12, CategoryId = 11, Image = "/images/products/AL044.jpg", Description = "Giường ngủ có thiết kế bệt thấp, mang phong cách tối giản và sang trọng. Khung giường và bệ đỡ nệm được làm từ gỗ veneer với tông màu nâu đậm. Đầu giường có kích thước lớn, thường được bọc vải, tạo điểm tựa thoải mái. Thiết kế tạo cảm giác căn phòng rộng rãi hơn và thường đi kèm với các bàn tab/kệ nổi tích hợp ở hai bên đầu giường."},
                new Product { Name = "Giường ngủ bệt kiểu Nhật", Price = 4250000, Quantity = 17, CategoryId = 11, Image = "/images/products/AL045.png", Description = "Giường ngủ có thiết kế bệt gần sát sàn nhà, theo phong cách Nhật Bản. Giường có khung gỗ hình chữ nhật lớn, bao quanh nệm, tạo thành một bệ đỡ rộng rãi có thể dùng để đặt sách, điện thoại hoặc làm nơi ngồi. Thân giường được làm từ gỗ công nghiệp có tông màu nâu trung tính. Thiết kế này mang lại cảm giác ổn định, vững chắc và tối giản hóa không gian phòng ngủ." },
                new Product { Name = "Giường ngủ gỗ trắng nhỏ có ngăn kéo", Price = 990000, Quantity = 19, CategoryId = 11, Image = "/images/products/AL046.jpg", Description = "Giường ngủ có kích thước nhỏ, toàn bộ thân và khung giường được phủ melamine màu trắng. Giường có thiết kế hộp, với ngăn kéo lớn được tích hợp ngay dưới gầm giường ở một hoặc cả hai bên, cung cấp không gian lưu trữ hiệu quả. Đầu giường đơn giản, thẳng hoặc cong nhẹ. Sản phẩm phù hợp cho phòng trẻ em, phòng trọ hoặc căn hộ nhỏ nhờ khả năng tiết kiệm diện tích tối đa." },
                new Product { Name = "Giường ngủ gỗ tròn sang trọng", Price = 5190000, Quantity = 11, CategoryId = 11, Image = "/images/products/AL047.jpg", Description = "Giường ngủ có hình dáng tròn hoặc bán nguyệt độc đáo, mang phong cách thiết kế cao cấp. Khung giường được chế tác từ gỗ veneer với các đường cong mượt mà, tông màu nâu trầm ấm. Đầu giường thường có kích thước lớn, được bọc đệm hoặc làm từ chất liệu cao cấp. Thiết kế là tâm điểm của phòng ngủ, tạo sự mềm mại và phá cách." },
                new Product { Name = "Giường tầng khung sắt hiện đại", Price = 1950000, Quantity = 17, CategoryId = 11, Image = "/images/products/AL048.jpg", Description = "Giường tầng có cấu trúc đứng, bao gồm hai tầng giường ngủ xếp chồng lên nhau, lý tưởng để tiết kiệm không gian. Khung giường được làm bằng sắt sơn tĩnh điện màu đen đảm bảo độ bền và chắc chắn. Giường tích hợp thang leo thẳng đứng cố định. Thiết kế đơn giản, mạnh mẽ, phù hợp cho phòng trẻ em, ký túc xá hoặc các không gian tập thể." },
                new Product { Name = "Kệ tivi gỗ sồi tích hợp ngăn kéo để đồ", Price = 9800000, Quantity = 15, CategoryId = 12, Image = "/images/products/AL049.jpg", Description = "Kệ tivi có thiết kế module, dài và thấp, mang phong cách hiện đại giữa thế kỷ. Kệ được làm từ gỗ công nghiệp có vân gỗ sồi, tông màu nâu ấm. Cấu trúc kệ bao gồm một khối trung tâm dài và hai khối tủ cao hơn ở hai bên. Tất cả các khối đều có ngăn kéo kín và không tay nắm hoặc tay nắm ẩn, cung cấp không gian lưu trữ lớn. Kệ đứng trên chân gỗ nhỏ, tạo sự thanh thoát." },
                new Product { Name = "Kệ tivi vân gỗ tự nhiên với 4 ngăn kéo", Price = 2990000, Quantity = 5, CategoryId = 12, Image = "/images/products/AL050.jpg", Description = "Kệ tivi có thiết kế hình hộp chữ nhật thấp, mang phong cách Bắc Âu hiện đại. Kệ được làm từ gỗ công nghiệp với sự kết hợp màu sắc tương phản: mặt trên và khung vân gỗ sáng, kết hợp với các ngăn kéo mặt trắng. Kệ đứng trên chân gỗ tròn thon gọn, có khoang mở ở giữa, lý tưởng để đặt thiết bị điện tử, và hai ngăn kéo ở mỗi bên, cung cấp không gian cất giữ." },
                new Product { Name = "Kệ tivi gỗ óc chó", Price = 16500000, Quantity = 20, CategoryId = 12, Image = "/images/products/AL051.jpg", Description = "Kệ tivi có thiết kế độc đáo với các đường cong ở cạnh và chân đỡ. Kệ được chế tác từ gỗ óc chó với đường vân gỗ nổi bật và tông màu nâu đậm. Kệ có hai khoang kín với cánh mở hoặc cánh lùa ở hai bên và một khoang mở ở trung tâm để đặt loa hoặc đầu đĩa. Phía dưới khoang mở còn có thêm một ngăn kéo. Kệ đứng trên chân đế cong, tạo vẻ ngoài mềm mại và sang trọng." },
                new Product { Name = "Kệ tivi treo tường gỗ thông tự nhiên", Price = 8700000, Quantity = 6, CategoryId = 12, Image = "/images/products/AL052.jpg", Description = "Kệ tivi thiết kế kiểu treo tường, giúp giải phóng không gian sàn và tạo vẻ hiện đại. Kệ có hình hộp chữ nhật mỏng, được làm từ gỗ thông tự nhiên. Kệ được trang bị các ngăn kéo kín với tay nắm kim loại nhỏ, cung cấp không gian lưu trữ gọn gàng cho các thiết bị và phụ kiện. Thiết kế giúp lý tưởng hoá không gian sống tối giản, giúp việc vệ sinh sàn nhà dễ dàng hơn." },
                new Product { Name = "Đèn ngủ để bàn bóng tròn", Price = 700000, Quantity = 19, CategoryId = 13, Image = "/images/products/AL053.jpg", Description = "Đèn ngủ để bàn có thiết kế tối giản, hiện đại, mang phong cách Mid-century. Đèn có thân và đế làm từ kim loại, mạ màu vàng đồng, tạo vẻ ngoài sang trọng. Chụp đèn là quả cầu thủy tinh màu trắng sữa hoặc trắng đục, phát ra ánh sáng dịu nhẹ. Cấu trúc đèn thường có thân cong hoặc hình chữ U, lý tưởng để đặt trên bàn đầu giường hoặc bàn làm việc." },
                new Product { Name = "Đèn ngủ để bàn thiết kế thuỷ tinh", Price = 1200000, Quantity = 18, CategoryId = 13, Image = "/images/products/AL054.jpg", Description = "Đèn ngủ để bàn mang phong cách tân cổ điển. Chân đèn có thiết kế cầu kỳ, với phần thân giữa được làm bằng thủy tinh cắt giác, tạo điểm nhấn lấp lánh khi có ánh sáng. Chụp đèn hình nón hoặc hình trụ, thường được làm bằng vải dệt có họa tiết đặc biệt họa tiết lưới, cho ánh sáng vàng ấm áp, phù hợp cho không gian phòng ngủ lãng mạn." },
                new Product { Name = "Đèn cây trang trí tích hợp mặt bàn nhỏ", Price = 3250000, Quantity = 11, CategoryId = 13, Image = "/images/products/AL055.jpg", Description = "Đèn cây đứng có thiết kế đa năng, tích hợp thêm một mặt bàn nhỏ cố định ở thân đèn. Thân đèn là sự kết hợp giữa kim loại màu vàng đồng và mặt bàn gỗ. Chụp đèn hình nón hoặc hình chuông, có thể điều chỉnh góc chiếu. Mặt bàn nhỏ tích hợp tiện ích như sạc USB hoặc sạc không dây, lý tưởng để đặt cốc cà phê, điện thoại hoặc sách." },
                new Product { Name = "Đèn ngủ cây để phòng ngủ", Price = 1680000, Quantity = 8, CategoryId = 13, Image = "/images/products/AL056.jpg", Description = "Đèn cây đứng có thiết kế cổ điển và trang nhã. Thân đèn thẳng đứng, mảnh dẻ, làm từ kim loại sơn đen, đứng vững trên một đế tròn. Chụp đèn hình nón lớn, được làm bằng vải xếp ly màu vàng kem. Đèn tạo ra ánh sáng vàng ấm và khuếch tán, phù hợp để chiếu sáng không gian phòng khách hoặc phòng ngủ, mang lại cảm giác dễ chịu." },
                new Product { Name = "Đèn rọi gắn tường đọc sách", Price = 230000, Quantity = 14, CategoryId = 13, Image = "/images/products/AL057.jpg", Description = "Đèn gắn tường được thiết kế chuyên biệt cho mục đích đọc sách, với phong cách tối giản và công nghiệp. Đèn có thân đèn dạng vòi sen linh hoạt, cho phép người dùng điều chỉnh hướng ánh sáng chính xác. Đầu đèn nhỏ gọn, sử dụng công nghệ LED tập trung ánh sáng. Đèn được gắn trực tiếp lên tường hoặc đầu giường, lý tưởng để sử dụng làm đèn đọc sách ban đêm mà không làm phiền người bên cạnh." },
                new Product { Name = "Tủ giày dép gỗ kiểu dáng hiện đại", Price = 3700000, Quantity = 8, CategoryId = 14, Image = "/images/products/AL058.jpg", Description = "Tủ giày đứng, có kích thước nhỏ gọn, thiết kế theo phong cách hiện đại. Tủ được làm bằng gỗ công nghiệp với vân gỗ nâu ấm. Cấu trúc tủ chia thành ba phần chức năng: ngăn kéo nhỏ ở trên cùng để đựng chìa khóa/phụ kiện; khoang tủ hai cánh ở giữa với các kệ bên trong để cất giày; và khoang mở ở dưới cùng để giày thường xuyên sử dụng. Tủ đứng trên chân gỗ nhỏ, có chi tiết kim loại trang trí." },
                new Product { Name = "Tủ giày gỗ 4 cánh cho gia đình", Price = 3400000, Quantity = 8, CategoryId = 14, Image = "/images/products/AL059.jpg", Description = "Tủ giày hình hộp dài, có kích thước lớn, phù hợp cho gia đình đông thành viên. Tủ sử dụng sự kết hợp của màu sắc: khung và đỉnh tủ là vân gỗ, cánh tủ là màu trắng, tạo sự tương phản hiện đại. Tủ có bốn cánh mở dọc và một ngăn kéo ngang ở giữa, cung cấp sức chứa lớn. Đỉnh tủ được thiết kế có viền cao, tiện lợi làm nơi đặt đồ trang trí hoặc túi xách. Dưới cùng là một khoang mở thấp để giày đi lại hàng ngày." },
                new Product { Name = "Tủ giày gỗ 3 tầng", Price = 2800000, Quantity = 13, CategoryId = 14, Image = "/images/products/AL060.jpg", Description = "Tủ giày đứng cao, thiết kế mỏng và thanh lịch, lý tưởng cho không gian nhỏ hẹp. Tủ được làm bằng gỗ công nghiệp với tông màu nâu đen đậm. Tủ có hai khoang trên cùng là ngăn kéo hoặc cánh mở thông thường. Điểm đặc trưng là phần khoang dưới sử dụng cánh lật nghiêng, giúp tối ưu hóa không gian lưu trữ giày dép mà không chiếm nhiều diện tích. Thiết kế giúp phòng tránh mùi và giữ giày gọn gàng." }
            };
            context.Products.AddRange(products);
            await context.SaveChangesAsync();
        }

        public static async Task SeedCustomersAsync(ApplicationDbContext context)
        {
            if (context.Customers.Any())
            {
                context.Customers.RemoveRange(context.Customers);
                await context.SaveChangesAsync();
            }

            // Mật khẩu cơ bản cho tất cả khách hàng là "123@"
            const string basePassword = "123@";

            var customers = new List<Customer>
            {
                // Cập nhật: TotalOrders -> TotalSpent, Tier được điều chỉnh theo TotalSpent.
                // Ngưỡng: Diamond >= 80M (15%), Gold >= 40M (10%), Silver >= 10M (5%).

                // 1-10
                new Customer { FullName = "Trần Thanh Tú", Phone = "0901112233", Email = "tu.tran@example.com", Address = "25 Đường Hùng Vương, P.1, Quận 1", TotalSpent = 45_500_000m, Tier = MembershipTier.Gold, Username = "thanhtu", PasswordHash = BCrypt.Net.BCrypt.HashPassword("thanhtu" + basePassword), CreatedDate = new DateTime(2023, 10, 15) },
                new Customer { FullName = "Lê Hoàng Anh", Phone = "0902223344", Email = "hoanganh.le@example.com", Address = "101 Nguyễn Thị Minh Khai, P.5, Quận 3", TotalSpent = 7_200_000m, Tier = MembershipTier.Standard, Username = "hoanganh", PasswordHash = BCrypt.Net.BCrypt.HashPassword("hoanganh" + basePassword), CreatedDate = new DateTime(2024, 01, 20) },
                new Customer { FullName = "Phạm Thị Mai", Phone = "0903334455", Email = "mai.pham@example.com", Address = "78 Cao Thắng, P.12, Quận 10", TotalSpent = 110_000_000m, Tier = MembershipTier.Diamond, Username = "thimai", PasswordHash = BCrypt.Net.BCrypt.HashPassword("thimai" + basePassword), CreatedDate = new DateTime(2023, 05, 01) },
                new Customer { FullName = "Đỗ Minh Khang", Phone = "0904445566", Email = "khang.do@example.com", Address = "33 Phan Đăng Lưu, P.7, Quận Phú Nhuận", TotalSpent = 2_100_000m, Tier = MembershipTier.Standard, Username = "minhkhang", PasswordHash = BCrypt.Net.BCrypt.HashPassword("minhkhang" + basePassword), CreatedDate = new DateTime(2024, 04, 10) },
                new Customer { FullName = "Vũ Hải Yến", Phone = "0905556677", Email = "yenh.vu@example.com", Address = "99 Cộng Hòa, P.13, Quận Tân Bình", TotalSpent = 9_500_000m, Tier = MembershipTier.Standard, Username = "haiyen", PasswordHash = BCrypt.Net.BCrypt.HashPassword("haiyen" + basePassword), CreatedDate = new DateTime(2024, 09, 01) },
                new Customer { FullName = "Ngô Trọng Nghĩa", Phone = "0906667788", Email = "nghia.ngo@example.com", Address = "65 Điện Biên Phủ, P.22, Quận Bình Thạnh", TotalSpent = 15_800_000m, Tier = MembershipTier.Silver, Username = "trongnghia", PasswordHash = BCrypt.Net.BCrypt.HashPassword("trongnghia" + basePassword), CreatedDate = new DateTime(2023, 08, 28) },
                new Customer { FullName = "Huỳnh Ngọc Diệp", Phone = "0907778899", Email = "diep.huynh@example.com", Address = "1A Phạm Văn Đồng, P.3, Quận Gò Vấp", TotalSpent = 6_400_000m, Tier = MembershipTier.Standard, Username = "ngocdiep", PasswordHash = BCrypt.Net.BCrypt.HashPassword("ngocdiep" + basePassword), CreatedDate = new DateTime(2024, 02, 14) },
                new Customer { FullName = "Hoàng Trung Kiên", Phone = "0908889900", Email = "kien.hoang@example.com", Address = "55 Lê Duẩn, P. Bến Nghé, Quận 1", TotalSpent = 85_200_000m, Tier = MembershipTier.Diamond, Username = "trungkien", PasswordHash = BCrypt.Net.BCrypt.HashPassword("trungkien" + basePassword), CreatedDate = new DateTime(2022, 12, 12) },
                new Customer { FullName = "Bùi Kim Ngân", Phone = "0909990011", Email = "ngan.bui@example.com", Address = "202 Lý Thường Kiệt, P.8, Quận Tân Bình", TotalSpent = 52_000_000m, Tier = MembershipTier.Gold, Username = "kimngan", PasswordHash = BCrypt.Net.BCrypt.HashPassword("kimngan" + basePassword), CreatedDate = new DateTime(2023, 03, 05) },
                new Customer { FullName = "Dương Quang Huy", Phone = "0910001122", Email = "huy.duong@example.com", Address = "45 Nguyễn Trãi, P. Bến Thành, Quận 1", TotalSpent = 12_800_000m, Tier = MembershipTier.Silver, Username = "quanghuy", PasswordHash = BCrypt.Net.BCrypt.HashPassword("quanghuy" + basePassword), CreatedDate = new DateTime(2024, 07, 19) },

                // 11-20
                new Customer { FullName = "Phan Thanh Liêm", Phone = "0911112233", Email = "liem.phan@example.com", Address = "8B Lê Lợi, P. Bến Nghé, Quận 1", TotalSpent = 1_500_000m, Tier = MembershipTier.Standard, Username = "thanhliem", PasswordHash = BCrypt.Net.BCrypt.HashPassword("thanhliem" + basePassword), CreatedDate = new DateTime(2024, 08, 05) },
                new Customer { FullName = "Đinh Ngọc Hà", Phone = "0912223344", Email = "ha.dinh@example.com", Address = "113 Trần Hưng Đạo, P.6, Quận 5", TotalSpent = 95_000_000m, Tier = MembershipTier.Diamond, Username = "ngochah", PasswordHash = BCrypt.Net.BCrypt.HashPassword("ngochah" + basePassword), CreatedDate = new DateTime(2023, 01, 11) },
                new Customer { FullName = "Trịnh Xuân Trường", Phone = "0913334455", Email = "truong.trinh@example.com", Address = "50 Nguyễn Văn Cừ, P. Cầu Ông Lãnh, Quận 1", TotalSpent = 3_900_000m, Tier = MembershipTier.Standard, Username = "xuantruong", PasswordHash = BCrypt.Net.BCrypt.HashPassword("xuantruong" + basePassword), CreatedDate = new DateTime(2024, 05, 23) },
                new Customer { FullName = "Võ Kim Tuyến", Phone = "0914445566", Email = "tuyen.vo@example.com", Address = "18 Lý Thái Tổ, P.8, Quận 3", TotalSpent = 10_000_000m, Tier = MembershipTier.Silver, Username = "kimtuyen", PasswordHash = BCrypt.Net.BCrypt.HashPassword("kimtuyen" + basePassword), CreatedDate = new DateTime(2023, 11, 28) },
                new Customer { FullName = "Nguyễn Đình Bảo", Phone = "0915556677", Email = "bao.nguyen@example.com", Address = "255 Xô Viết Nghệ Tĩnh, P.21, Quận Bình Thạnh", TotalSpent = 800_000m, Tier = MembershipTier.Standard, Username = "dinhmbao", PasswordHash = BCrypt.Net.BCrypt.HashPassword("dinhmbao" + basePassword), CreatedDate = new DateTime(2024, 11, 01) },
                new Customer { FullName = "Tô Ngọc Ánh", Phone = "0916667788", Email = "anh.to@example.com", Address = "192 Hoàng Văn Thụ, P.8, Quận Phú Nhuận", TotalSpent = 41_200_000m, Tier = MembershipTier.Gold, Username = "ngocanh", PasswordHash = BCrypt.Net.BCrypt.HashPassword("ngocanh" + basePassword), CreatedDate = new DateTime(2023, 06, 17) },
                new Customer { FullName = "Lý Gia Phát", Phone = "0917778899", Email = "phat.ly@example.com", Address = "400 Lê Hồng Phong, P.1, Quận 10", TotalSpent = 8_900_000m, Tier = MembershipTier.Standard, Username = "giaphat", PasswordHash = BCrypt.Net.BCrypt.HashPassword("giaphat" + basePassword), CreatedDate = new DateTime(2024, 03, 08) },
                new Customer { FullName = "Châu Bảo Ngọc", Phone = "0918889900", Email = "ngoc.chau@example.com", Address = "77 Trường Sơn, P.2, Quận Tân Bình", TotalSpent = 55_000_000m, Tier = MembershipTier.Gold, Username = "baongoc", PasswordHash = BCrypt.Net.BCrypt.HashPassword("baongoc" + basePassword), CreatedDate = new DateTime(2023, 04, 25) },
                new Customer { FullName = "Lâm Gia Hưng", Phone = "0919990011", Email = "hung.lam@example.com", Address = "15 Hồ Tùng Mậu, P. Bến Nghé, Quận 1", TotalSpent = 9_900_000m, Tier = MembershipTier.Standard, Username = "giahung", PasswordHash = BCrypt.Net.BCrypt.HashPassword("giahung" + basePassword), CreatedDate = new DateTime(2024, 01, 05) },
                new Customer { FullName = "Hồ Ngọc Phương", Phone = "0920001122", Email = "phuong.ho@example.com", Address = "234 Võ Văn Tần, P.5, Quận 3", TotalSpent = 120_000_000m, Tier = MembershipTier.Diamond, Username = "ngocphuong", PasswordHash = BCrypt.Net.BCrypt.HashPassword("ngocphuong" + basePassword), CreatedDate = new DateTime(2022, 11, 01) },

                // 21-30
                new Customer { FullName = "Nguyễn Minh Quân", Phone = "0921112233", Email = "quan.nguyen@example.com", Address = "35 Mạc Đĩnh Chi, P. Đa Kao, Quận 1", TotalSpent = 10_500_000m, Tier = MembershipTier.Silver, Username = "minhquan", PasswordHash = BCrypt.Net.BCrypt.HashPassword("minhquan" + basePassword), CreatedDate = new DateTime(2023, 12, 19) },
                new Customer { FullName = "Cao Mỹ Duyên", Phone = "0922223344", Email = "duyen.cao@example.com", Address = "10 Thống Nhất, P. Bình Thọ, Thủ Đức", TotalSpent = 6_000_000m, Tier = MembershipTier.Standard, Username = "myduyen", PasswordHash = BCrypt.Net.BCrypt.HashPassword("myduyen" + basePassword), CreatedDate = new DateTime(2024, 06, 12) },
                new Customer { FullName = "Trần Thanh Sơn", Phone = "0923334455", Email = "son.tran@example.com", Address = "27 Trần Quốc Thảo, P.7, Quận 3", TotalSpent = 48_000_000m, Tier = MembershipTier.Gold, Username = "thanhson", PasswordHash = BCrypt.Net.BCrypt.HashPassword("thanhson" + basePassword), CreatedDate = new DateTime(2023, 02, 28) },
                new Customer { FullName = "Bùi Thị Thuý", Phone = "0924445566", Email = "thuy.bui@example.com", Address = "88 Hoàng Diệu, P.1, Quận 4", TotalSpent = 2_800_000m, Tier = MembershipTier.Standard, Username = "thuybui", PasswordHash = BCrypt.Net.BCrypt.HashPassword("thuybui" + basePassword), CreatedDate = new DateTime(2024, 07, 30) },
                new Customer { FullName = "Đặng Văn Nam", Phone = "0925556677", Email = "nam.dang@example.com", Address = "140 Pasteur, P.6, Quận 3", TotalSpent = 150_000_000m, Tier = MembershipTier.Diamond, Username = "vannamm", PasswordHash = BCrypt.Net.BCrypt.HashPassword("vannamm" + basePassword), CreatedDate = new DateTime(2022, 10, 20) },
                new Customer { FullName = "Võ Minh Đức", Phone = "0926667788", Email = "duc.vo@example.com", Address = "299 Nam Kỳ Khởi Nghĩa, P.7, Quận 3", TotalSpent = 40_000_000m, Tier = MembershipTier.Gold, Username = "minhduc", PasswordHash = BCrypt.Net.BCrypt.HashPassword("minhduc" + basePassword), CreatedDate = new DateTime(2023, 07, 07) },
                new Customer { FullName = "Ngô Hà Thu", Phone = "0927778899", Email = "thu.ngo@example.com", Address = "52 Nguyễn Đình Chiểu, P. Đa Kao, Quận 1", TotalSpent = 5_500_000m, Tier = MembershipTier.Standard, Username = "hathu", PasswordHash = BCrypt.Net.BCrypt.HashPassword("hathu" + basePassword), CreatedDate = new DateTime(2024, 05, 05) },
                new Customer { FullName = "Lê Việt Hùng", Phone = "0928889900", Email = "hung.le@example.com", Address = "177 Lê Lai, P. Bến Thành, Quận 1", TotalSpent = 180_000_000m, Tier = MembershipTier.Diamond, Username = "viethung", PasswordHash = BCrypt.Net.BCrypt.HashPassword("viethung" + basePassword), CreatedDate = new DateTime(2022, 09, 10) },
                new Customer { FullName = "Phan Ái Linh", Phone = "0929990011", Email = "linh.phan@example.com", Address = "300 Cách Mạng Tháng 8, P.10, Quận 3", TotalSpent = 60_000_000m, Tier = MembershipTier.Gold, Username = "ailinh", PasswordHash = BCrypt.Net.BCrypt.HashPassword("ailinh" + basePassword), CreatedDate = new DateTime(2023, 04, 01) },
                new Customer { FullName = "Đinh Công Minh", Phone = "0930001122", Email = "minh.dinh@example.com", Address = "180 Đinh Tiên Hoàng, P. Đa Kao, Quận 1", TotalSpent = 19_100_000m, Tier = MembershipTier.Silver, Username = "congminh", PasswordHash = BCrypt.Net.BCrypt.HashPassword("congminh" + basePassword), CreatedDate = new DateTime(2023, 09, 21) },

                // 31-40
                new Customer { FullName = "Hoàng Thị Huyền", Phone = "0931112233", Email = "huyen.hoang@example.com", Address = "99 Nguyễn Thị Thập, P. Tân Phú, Quận 7", TotalSpent = 3_500_000m, Tier = MembershipTier.Standard, Username = "thihuyen", PasswordHash = BCrypt.Net.BCrypt.HashPassword("thihuyen" + basePassword), CreatedDate = new DateTime(2024, 08, 15) },
                new Customer { FullName = "Tăng Minh Nhật", Phone = "0932223344", Email = "nhat.tang@example.com", Address = "66 Nguyễn Văn Linh, P. Tân Phong, Quận 7", TotalSpent = 1_200_000m, Tier = MembershipTier.Standard, Username = "minhnhat", PasswordHash = BCrypt.Net.BCrypt.HashPassword("minhnhat" + basePassword), CreatedDate = new DateTime(2024, 10, 25) },
                new Customer { FullName = "Kiều Thị Loan", Phone = "0933334455", Email = "loan.kieu@example.com", Address = "45 Nguyễn Oanh, P.10, Quận Gò Vấp", TotalSpent = 48_500_000m, Tier = MembershipTier.Gold, Username = "thiloan", PasswordHash = BCrypt.Net.BCrypt.HashPassword("thiloan" + basePassword), CreatedDate = new DateTime(2023, 03, 14) },
                new Customer { FullName = "Lương Đình Phong", Phone = "0934445566", Email = "phong.luong@example.com", Address = "120 Lạc Long Quân, P.5, Quận 11", TotalSpent = 8_700_000m, Tier = MembershipTier.Standard, Username = "dinhphong", PasswordHash = BCrypt.Net.BCrypt.HashPassword("dinhphong" + basePassword), CreatedDate = new DateTime(2024, 01, 29) },
                new Customer { FullName = "Hà Kim Chi", Phone = "0935556677", Email = "chi.ha@example.com", Address = "222 Phan Văn Trị, P.11, Quận Bình Thạnh", TotalSpent = 99_000_000m, Tier = MembershipTier.Diamond, Username = "kimchi", PasswordHash = BCrypt.Net.BCrypt.HashPassword("kimchi" + basePassword), CreatedDate = new DateTime(2022, 11, 25) },
                new Customer { FullName = "Trần Thanh Bình", Phone = "0936667788", Email = "binh.tran@example.com", Address = "333 Lý Thái Tổ, P.9, Quận 10", TotalSpent = 4_200_000m, Tier = MembershipTier.Standard, Username = "thanhbinh", PasswordHash = BCrypt.Net.BCrypt.HashPassword("thanhbinh" + basePassword), CreatedDate = new DateTime(2024, 04, 03) },
                new Customer { FullName = "Nguyễn Hữu Thiện", Phone = "0937778899", Email = "thien.nguyen@example.com", Address = "55 Nguyễn Cư Trinh, P. Nguyễn Cư Trinh, Quận 1", TotalSpent = 65_000_000m, Tier = MembershipTier.Gold, Username = "huuthien", PasswordHash = BCrypt.Net.BCrypt.HashPassword("huuthien" + basePassword), CreatedDate = new DateTime(2023, 06, 01) },
                new Customer { FullName = "Phạm Gia Kiệt", Phone = "0938889900", Email = "kiet.pham@example.com", Address = "70 Sư Vạn Hạnh, P.13, Quận 10", TotalSpent = 10_000_000m, Tier = MembershipTier.Silver, Username = "giakiet", PasswordHash = BCrypt.Net.BCrypt.HashPassword("giakiet" + basePassword), CreatedDate = new DateTime(2023, 10, 01) },
                new Customer { FullName = "Lê Khánh Ngọc", Phone = "0939990011", Email = "ngoc.le@example.com", Address = "150 Hoàng Hoa Thám, P.12, Quận Tân Bình", TotalSpent = 1_100_000m, Tier = MembershipTier.Standard, Username = "khanhngoc", PasswordHash = BCrypt.Net.BCrypt.HashPassword("khanhngoc" + basePassword), CreatedDate = new DateTime(2024, 09, 18) },
                new Customer { FullName = "Đào Tuấn Minh", Phone = "0940001122", Email = "minh.dao@example.com", Address = "25 Trần Quang Khải, P. Tân Định, Quận 1", TotalSpent = 90_000_000m, Tier = MembershipTier.Diamond, Username = "tuanminh", PasswordHash = BCrypt.Net.BCrypt.HashPassword("tuanminh" + basePassword), CreatedDate = new DateTime(2022, 10, 05) },

                // 41-50
                new Customer { FullName = "Vũ Đình Hiếu", Phone = "0941112233", Email = "hieu.vu@example.com", Address = "19 Phan Chu Trinh, P. Bến Thành, Quận 1", TotalSpent = 13_500_000m, Tier = MembershipTier.Silver, Username = "dinhhieu", PasswordHash = BCrypt.Net.BCrypt.HashPassword("dinhhieu" + basePassword), CreatedDate = new DateTime(2023, 08, 08) },
                new Customer { FullName = "Ngô Thị Diễm", Phone = "0942223344", Email = "diem.ngo@example.com", Address = "400 CMT8, P.11, Quận 3", TotalSpent = 4_800_000m, Tier = MembershipTier.Standard, Username = "thidiem", PasswordHash = BCrypt.Net.BCrypt.HashPassword("thidiem" + basePassword), CreatedDate = new DateTime(2024, 06, 25) },
                new Customer { FullName = "Chung Anh Tú", Phone = "0943334455", Email = "tu.chung@example.com", Address = "77 Nguyễn Văn Nghi, P.7, Quận Gò Vấp", TotalSpent = 40_100_000m, Tier = MembershipTier.Gold, Username = "anhtu", PasswordHash = BCrypt.Net.BCrypt.HashPassword("anhtu" + basePassword), CreatedDate = new DateTime(2023, 02, 01) },
                new Customer { FullName = "Hoàng Minh Trí", Phone = "0944445566", Email = "tri.hoang@example.com", Address = "115 Bùi Thị Xuân, P. Phạm Ngũ Lão, Quận 1", TotalSpent = 2_000_000m, Tier = MembershipTier.Standard, Username = "minhtri", PasswordHash = BCrypt.Net.BCrypt.HashPassword("minhtri" + basePassword), CreatedDate = new DateTime(2024, 05, 17) },
                new Customer { FullName = "Trần Cẩm Ly", Phone = "0945556677", Email = "ly.tran@example.com", Address = "22 Hậu Giang, P.2, Quận 6", TotalSpent = 16_700_000m, Tier = MembershipTier.Silver, Username = "camly", PasswordHash = BCrypt.Net.BCrypt.HashPassword("camly" + basePassword), CreatedDate = new DateTime(2023, 11, 05) },
                new Customer { FullName = "Lý Minh Triết", Phone = "0946667788", Email = "triet.ly@example.com", Address = "165 Vạn Kiếp, P.3, Quận Bình Thạnh", TotalSpent = 7_500_000m, Tier = MembershipTier.Standard, Username = "minhtriet", PasswordHash = BCrypt.Net.BCrypt.HashPassword("minhtriet" + basePassword), CreatedDate = new DateTime(2024, 03, 11) },
                new Customer { FullName = "Phạm Hồng Ngọc", Phone = "0947778899", Email = "ngoc.pham@example.com", Address = "44 Nguyễn Chí Thanh, P.2, Quận 5", TotalSpent = 75_000_000m, Tier = MembershipTier.Gold, Username = "hongngoc", PasswordHash = BCrypt.Net.BCrypt.HashPassword("hongngoc" + basePassword), CreatedDate = new DateTime(2022, 12, 30) }, // Gần Diamond, vẫn là Gold
                new Customer { FullName = "Đinh Gia Huy", Phone = "0948889900", Email = "huy.dinh@example.com", Address = "89 Hồ Học Lãm, P. An Lạc, Quận Bình Tân", TotalSpent = 50_000_000m, Tier = MembershipTier.Gold, Username = "giahuy", PasswordHash = BCrypt.Net.BCrypt.HashPassword("giahuy" + basePassword), CreatedDate = new DateTime(2023, 05, 19) },
                new Customer { FullName = "Vương Cát Tường", Phone = "0949990011", Email = "tuong.vuong@example.com", Address = "123 Bà Hom, P.13, Quận 6", TotalSpent = 6_200_000m, Tier = MembershipTier.Standard, Username = "cattuong", PasswordHash = BCrypt.Net.BCrypt.HashPassword("cattuong" + basePassword), CreatedDate = new DateTime(2024, 02, 07) },
                new Customer { FullName = "Lê Nhật Quang", Phone = "0950001122", Email = "quang.le@example.com", Address = "600 Trường Chinh, P.15, Quận Tân Bình", TotalSpent = 115_000_000m, Tier = MembershipTier.Diamond, Username = "nhatquang", PasswordHash = BCrypt.Net.BCrypt.HashPassword("nhatquang" + basePassword), CreatedDate = new DateTime(2022, 09, 28) }
            };

            context.Customers.AddRange(customers);
            await context.SaveChangesAsync();
        }

        public static async Task SeedOrdersAsync(ApplicationDbContext context)
        {
            // 1. Kiểm tra và xóa dữ liệu cũ
            if (context.Orders.Any() || context.OrderDetails.Any())
            {
                // Xóa OrderDetails trước vì có khóa ngoại tới Orders (và Product)
                context.OrderDetails.RemoveRange(await context.OrderDetails.ToListAsync());
                await context.SaveChangesAsync();

                context.Orders.RemoveRange(await context.Orders.ToListAsync());
                await context.SaveChangesAsync();
            }

            // 2. Lấy dữ liệu seed đã tạo từ hàm GetSeedData()
            var (orders, orderDetails) = GetSeedData();

            // 3. Thêm vào Context và lưu
            context.Orders.AddRange(orders);
            context.OrderDetails.AddRange(orderDetails); // Quan trọng: Thêm OrderDetails
            await context.SaveChangesAsync();
        }

        // Hàm đồng bộ để tạo dữ liệu Order và OrderDetail trong bộ nhớ
        public static (List<Order> orders, List<OrderDetail> orderDetails) GetSeedData()
        {
            var orders = new List<Order>();
            var orderDetails = new List<OrderDetail>();
            // Không cần dùng orderIdCounter/orderDetailIdCounter nếu bạn dùng Identity Column
            // int orderIdCounter = 1;
            // int orderDetailIdCounter = 1;

            // Dữ liệu sản phẩm (Giá gốc)
            var productPrices = new Dictionary<int, decimal>
    {
        { 1, 399000 }, { 2, 4500000 }, { 3, 1455000 }, { 4, 13200000 }, { 5, 2250000 },
        { 6, 915000 }, { 7, 5200000 }, { 8, 2800000 }, { 9, 6800000 }, { 10, 2400000 },
        { 11, 1950000 }, { 12, 780000 }, { 13, 6900000 }, { 14, 2000000 }, { 15, 2890000 },
        { 16, 6500000 }, { 17, 4200000 }, { 18, 3800000 }, { 19, 3500000 }, { 20, 3800000 },
        { 21, 4200000 }, { 22, 1300000 }, { 23, 2200000 }, { 24, 1290000 }, { 25, 5500000 },
        { 26, 8800000 }, { 27, 6000000 }, { 28, 280000 }, { 29, 190000 }, { 30, 220000 },
        { 31, 4290000 }, { 32, 3990000 }, { 33, 2800000 }, { 34, 2560000 }, { 35, 5200000 },
        { 36, 3800000 }, { 37, 3580000 }, { 38, 790000 }, { 39, 460000 }, { 40, 1270000 },
        { 41, 2750000 }, { 42, 890000 }, { 43, 1850000 }, { 44, 3600000 }, { 45, 4250000 },
        { 46, 990000 }, { 47, 5190000 }, { 48, 1950000 }, { 49, 9800000 }, { 50, 2990000 },
        { 51, 16500000 }, { 52, 8700000 }, { 53, 700000 }, { 54, 1200000 }, { 55, 3250000 },
        { 56, 1680000 }, { 57, 230000 }, { 58, 3700000 }, { 59, 3400000 }, { 60, 2800000 }
    };

            // 🔥 MAP CUSTOMER TIER VÀO CHIẾT KHẤU ĐỂ TÍNH TOTAL AMOUNT CHÍNH XÁC
            // Dựa trên TotalSpent Seed Data đã cập nhật: Diamond >= 80M (15%), Gold >= 40M (10%), Silver >= 10M (5%)
            var customerDiscounts = new Dictionary<int, decimal>
    {
        // 1-10
        { 1, 0.10m }, { 2, 0.00m }, { 3, 0.15m }, { 4, 0.00m }, { 5, 0.00m },
        { 6, 0.05m }, { 7, 0.00m }, { 8, 0.15m }, { 9, 0.10m }, { 10, 0.05m },
        // 11-20
        { 11, 0.00m }, { 12, 0.15m }, { 13, 0.00m }, { 14, 0.05m }, { 15, 0.00m },
        { 16, 0.10m }, { 17, 0.00m }, { 18, 0.10m }, { 19, 0.00m }, { 20, 0.15m },
        // 21-30
        { 21, 0.05m }, { 22, 0.00m }, { 23, 0.10m }, { 24, 0.00m }, { 25, 0.15m },
        { 26, 0.10m }, { 27, 0.00m }, { 28, 0.15m }, { 29, 0.10m }, { 30, 0.05m },
        // 31-40
        { 31, 0.00m }, { 32, 0.00m }, { 33, 0.10m }, { 34, 0.00m }, { 35, 0.15m },
        { 36, 0.00m }, { 37, 0.10m }, { 38, 0.05m }, { 39, 0.00m }, { 40, 0.15m },
        // 41-50
        { 41, 0.05m }, { 42, 0.00m }, { 43, 0.10m }, { 44, 0.00m }, { 45, 0.05m },
        { 46, 0.00m }, { 47, 0.10m }, { 48, 0.10m }, { 49, 0.00m }, { 50, 0.15m },
    };

            // Hàm hỗ trợ tính toán TotalAmount sau chiết khấu
            decimal CalculateTotal(List<OrderDetail> details, int customerId)
            {
                decimal subTotal = details.Sum(d => d.UnitPrice * d.Quantity);
                decimal discountRate = customerDiscounts.ContainsKey(customerId) ? customerDiscounts[customerId] : 0m;
                return subTotal * (1m - discountRate);
            }

            // --- TẠO 30 ĐƠN HÀNG MẪU ĐẦU TIÊN ---

            // Đơn hàng 1: Customer 8 (Diamond - Hoàng Trung Kiên) - Delivered
            var order1 = new Order
            {
                CustomerId = 8,
                OrderDate = new DateTime(2024, 01, 10),
                Status = OrderStatus.Delivered,
                ShippingAddress = "55 Lê Duẩn, P. Bến Nghé, Quận 1",
                ShippingPhone = "0908889900",
                CustomerNote = "Vui lòng giao hàng vào buổi chiều.",
                OrderDetails = new List<OrderDetail>
        {
            new OrderDetail { ProductId = 4, UnitPrice = productPrices[4], Quantity = 1 }, // Bộ bàn ăn 4 ghế gỗ sồi cổ điển (13.200.000)
            new OrderDetail { ProductId = 26, UnitPrice = productPrices[26], Quantity = 1 } // Ghế sofa bọc vải nhung (8.800.000)
        }
            };
            order1.TotalAmount = CalculateTotal(order1.OrderDetails.ToList(), order1.CustomerId); // 22,000,000 * (1 - 0.15) = 18,700,000
            orders.Add(order1);

            // Đơn hàng 2: Customer 45 (Silver - Trần Cẩm Ly) - Delivered
            var order2 = new Order
            {
                CustomerId = 45,
                OrderDate = new DateTime(2023, 11, 20),
                Status = OrderStatus.Delivered,
                ShippingAddress = "22 Hậu Giang, P.2, Quận 6",
                ShippingPhone = "0945556677",
                OrderDetails = new List<OrderDetail>
        {
            new OrderDetail { ProductId = 51, UnitPrice = productPrices[51], Quantity = 1 }, // Kệ tivi gỗ óc chó (16.500.000)
            new OrderDetail { ProductId = 47, UnitPrice = productPrices[47], Quantity = 1 } // Giường ngủ gỗ tròn sang trọng (5.190.000)
        }
            };
            order2.TotalAmount = CalculateTotal(order2.OrderDetails.ToList(), order2.CustomerId); // 21,690,000 * (1 - 0.05) = 20,605,500
            orders.Add(order2);

            // Đơn hàng 3: Customer 35 (Diamond - Hà Kim Chi) - Delivered
            var order3 = new Order
            {
                CustomerId = 35,
                OrderDate = new DateTime(2024, 04, 05),
                Status = OrderStatus.Delivered,
                ShippingAddress = "222 Phan Văn Trị, P.11, Quận Bình Thạnh",
                ShippingPhone = "0935556677",
                OrderDetails = new List<OrderDetail>
        {
            new OrderDetail { ProductId = 9, UnitPrice = productPrices[9], Quantity = 1 }, // Bàn làm việc chữ L gỗ sồi (6.800.000)
            new OrderDetail { ProductId = 40, UnitPrice = productPrices[40], Quantity = 2 } // Kệ sách đứng 6 tầng gỗ khung sắt (1.270.000)
        }
            };
            order3.TotalAmount = CalculateTotal(order3.OrderDetails.ToList(), order3.CustomerId); // 9,340,000 * (1 - 0.15) = 7,939,000
            orders.Add(order3);

            // Đơn hàng 4: Customer 2 (Standard - Lê Hoàng Anh) - Pending
            var order4 = new Order
            {
                CustomerId = 2,
                OrderDate = new DateTime(2024, 11, 28),
                Status = OrderStatus.Pending,
                ShippingAddress = "101 Nguyễn Thị Minh Khai, P.5, Quận 3",
                ShippingPhone = "0902223344",
                OrderDetails = new List<OrderDetail>
        {
            new OrderDetail { ProductId = 53, UnitPrice = productPrices[53], Quantity = 3 }, // Đèn ngủ để bàn bóng tròn (700.000)
            new OrderDetail { ProductId = 12, UnitPrice = productPrices[12], Quantity = 1 } // Bàn làm việc gỗ (780.000)
        }
            };
            order4.TotalAmount = CalculateTotal(order4.OrderDetails.ToList(), order4.CustomerId); // 2,880,000 * (1 - 0.00) = 2,880,000
            orders.Add(order4);

            // Đơn hàng 5: Customer 1 (Gold - Trần Thanh Tú) - Confirmed
            var order5 = new Order
            {
                CustomerId = 1,
                OrderDate = new DateTime(2024, 11, 25),
                Status = OrderStatus.Confirmed,
                ShippingAddress = "25 Đường Hùng Vương, P.1, Quận 1",
                ShippingPhone = "0901112233",
                OrderDetails = new List<OrderDetail>
        {
            new OrderDetail { ProductId = 13, UnitPrice = productPrices[13], Quantity = 1 }, // Bộ đôi bàn trà Reno nhám (6.900.000)
        }
            };
            order5.TotalAmount = CalculateTotal(order5.OrderDetails.ToList(), order5.CustomerId); // 6,900,000 * (1 - 0.10) = 6,210,000
            orders.Add(order5);

            // Đơn hàng 6: Customer 28 (Diamond - Lê Việt Hùng) - Shipping
            var order6 = new Order
            {
                CustomerId = 28,
                OrderDate = new DateTime(2024, 11, 27),
                Status = OrderStatus.Shipping,
                ShippingAddress = "177 Lê Lai, P. Bến Thành, Quận 1",
                ShippingPhone = "0928889900",
                OrderDetails = new List<OrderDetail>
        {
            new OrderDetail { ProductId = 32, UnitPrice = productPrices[32], Quantity = 1 }, // Tủ quần áo kính đen mờ khung nhôm gỗ (3.990.000)
            new OrderDetail { ProductId = 31, UnitPrice = productPrices[31], Quantity = 1 } // Tủ quần áo cánh kinh hiện đại (4.290.000)
        }
            };
            order6.TotalAmount = CalculateTotal(order6.OrderDetails.ToList(), order6.CustomerId); // 8,280,000 * (1 - 0.15) = 7,038,000
            orders.Add(order6);

            // Đơn hàng 7: Customer 49 (Standard - Vương Cát Tường) - Cancelled
            var order7 = new Order
            {
                CustomerId = 49,
                OrderDate = new DateTime(2024, 11, 15),
                Status = OrderStatus.Cancelled,
                CancelReason = "Khách đổi ý, muốn mua mẫu khác.",
                CancelledAt = new DateTime(2024, 11, 16),
                CancelledBy = "Customer",
                ShippingAddress = "123 Bà Hom, P.13, Quận 6",
                ShippingPhone = "0949990011",
                OrderDetails = new List<OrderDetail>
        {
            new OrderDetail { ProductId = 3, UnitPrice = productPrices[3], Quantity = 2 } // Bàn trà đạo bệt kiểu Nhật (1.455.000)
        }
            };
            order7.TotalAmount = CalculateTotal(order7.OrderDetails.ToList(), order7.CustomerId); // 2,910,000 * (1 - 0.00) = 2,910,000
            orders.Add(order7);

            // Đơn hàng 8: Customer 14 (Silver - Võ Kim Tuyến) - Picking
            var order8 = new Order
            {
                CustomerId = 14,
                OrderDate = new DateTime(2024, 11, 28),
                Status = OrderStatus.Picking,
                ShippingAddress = "18 Lý Thái Tổ, P.8, Quận 3",
                ShippingPhone = "0914445566",
                OrderDetails = new List<OrderDetail>
        {
            new OrderDetail { ProductId = 22, UnitPrice = productPrices[22], Quantity = 1 }, // Bàn trang điểm treo tường (1.300.000)
            new OrderDetail { ProductId = 23, UnitPrice = productPrices[23], Quantity = 1 } // Bàn trang điểm mini (2.200.000)
        }
            };
            order8.TotalAmount = CalculateTotal(order8.OrderDetails.ToList(), order8.CustomerId); // 3,500,000 * (1 - 0.05) = 3,325,000
            orders.Add(order8);

            // Đơn hàng 9: Customer 16 (Gold - Tô Ngọc Ánh) - Delivered
            var order9 = new Order
            {
                CustomerId = 16,
                OrderDate = new DateTime(2024, 02, 12),
                Status = OrderStatus.Delivered,
                ShippingAddress = "192 Hoàng Văn Thụ, P.8, Quận Phú Nhuận",
                ShippingPhone = "0916667788",
                OrderDetails = new List<OrderDetail>
        {
            new OrderDetail { ProductId = 5, UnitPrice = productPrices[5], Quantity = 1 }, // Bàn ăn đá Ceramic sang trọng (2.250.000)
            new OrderDetail { ProductId = 55, UnitPrice = productPrices[55], Quantity = 2 } // Đèn cây trang trí tích hợp mặt bàn nhỏ (3.250.000)
        }
            };
            order9.TotalAmount = CalculateTotal(order9.OrderDetails.ToList(), order9.CustomerId); // 8,750,000 * (1 - 0.10) = 7,875,000
            orders.Add(order9);

            // Đơn hàng 10: Customer 47 (Gold - Phạm Hồng Ngọc) - Shipping
            var order10 = new Order
            {
                CustomerId = 47,
                OrderDate = new DateTime(2024, 11, 26),
                Status = OrderStatus.Shipping,
                ShippingAddress = "44 Nguyễn Chí Thanh, P.2, Quận 5",
                ShippingPhone = "0947778899",
                OrderDetails = new List<OrderDetail>
        {
            new OrderDetail { ProductId = 44, UnitPrice = productPrices[44], Quantity = 1 }, // Giường ngủ thấp gỗ hiện đại (3.600.000)
            new OrderDetail { ProductId = 15, UnitPrice = productPrices[15], Quantity = 2 } // Bàn tab gỗ đầu giường có ngăn kéo (2.890.000)
        }
            };
            order10.TotalAmount = CalculateTotal(order10.OrderDetails.ToList(), order10.CustomerId); // 9,380,000 * (1 - 0.10) = 8,442,000
            orders.Add(order10);

            // Đơn hàng 11: Customer 11 (Standard - Phan Thanh Liêm) - Pending
            var order11 = new Order
            {
                CustomerId = 11,
                OrderDate = new DateTime(2024, 11, 29),
                Status = OrderStatus.Pending,
                ShippingAddress = "8B Lê Lợi, P. Bến Nghé, Quận 1",
                ShippingPhone = "0911112233",
                OrderDetails = new List<OrderDetail>
        {
            new OrderDetail { ProductId = 59, UnitPrice = productPrices[59], Quantity = 1 } // Tủ giày gỗ 4 cánh cho gia đình (3.400.000)
        }
            };
            order11.TotalAmount = CalculateTotal(order11.OrderDetails.ToList(), order11.CustomerId); // 3,400,000 * (1 - 0.00) = 3,400,000
            orders.Add(order11);

            // Đơn hàng 12: Customer 4 (Standard - Đỗ Minh Khang) - Cancelled
            var order12 = new Order
            {
                CustomerId = 4,
                OrderDate = new DateTime(2024, 05, 01),
                Status = OrderStatus.Cancelled,
                CancelReason = "Giao hàng không đúng hẹn.",
                CancelledAt = new DateTime(2024, 05, 02),
                CancelledBy = "Admin",
                ShippingAddress = "33 Phan Đăng Lưu, P.7, Quận Phú Nhuận",
                ShippingPhone = "0904445566",
                OrderDetails = new List<OrderDetail>
        {
            new OrderDetail { ProductId = 24, UnitPrice = productPrices[24], Quantity = 1 } // Ghế sofa đơn xám nhạt (1.290.000)
        }
            };
            order12.TotalAmount = CalculateTotal(order12.OrderDetails.ToList(), order12.CustomerId); // 1,290,000 * (1 - 0.00) = 1,290,000
            orders.Add(order12);

            // Đơn hàng 13: Customer 37 (Gold - Nguyễn Hữu Thiện) - Delivered
            var order13 = new Order
            {
                CustomerId = 37,
                OrderDate = new DateTime(2023, 07, 10),
                Status = OrderStatus.Delivered,
                ShippingAddress = "55 Nguyễn Cư Trinh, P. Nguyễn Cư Trinh, Quận 1",
                ShippingPhone = "0937778899",
                OrderDetails = new List<OrderDetail>
        {
            new OrderDetail { ProductId = 49, UnitPrice = productPrices[49], Quantity = 1 } // Kệ tivi gỗ sồi tích hợp ngăn kéo để đồ (9.800.000)
        }
            };
            order13.TotalAmount = CalculateTotal(order13.OrderDetails.ToList(), order13.CustomerId); // 9,800,000 * (1 - 0.10) = 8,820,000
            orders.Add(order13);

            // Đơn hàng 14: Customer 43 (Gold - Chung Anh Tú) - Picking
            var order14 = new Order
            {
                CustomerId = 43,
                OrderDate = new DateTime(2024, 11, 29),
                Status = OrderStatus.Picking,
                ShippingAddress = "77 Nguyễn Văn Nghi, P.7, Quận Gò Vấp",
                ShippingPhone = "0943334455",
                OrderDetails = new List<OrderDetail>
        {
            new OrderDetail { ProductId = 38, UnitPrice = productPrices[38], Quantity = 5 }, // Kệ sách góc tường vuông 5 tầng (790.000)
            new OrderDetail { ProductId = 42, UnitPrice = productPrices[42], Quantity = 2 } // Kệ sách để bàn 2 tầng có ngăn kéo (890.000)
        }
            };
            order14.TotalAmount = CalculateTotal(order14.OrderDetails.ToList(), order14.CustomerId); // 5,730,000 * (1 - 0.10) = 5,157,000
            orders.Add(order14);

            // Đơn hàng 15: Customer 25 (Diamond - Đặng Văn Nam) - Delivered
            var order15 = new Order
            {
                CustomerId = 25,
                OrderDate = new DateTime(2023, 09, 01),
                Status = OrderStatus.Delivered,
                ShippingAddress = "140 Pasteur, P.6, Quận 3",
                ShippingPhone = "0925556677",
                OrderDetails = new List<OrderDetail>
        {
            new OrderDetail { ProductId = 35, UnitPrice = productPrices[35], Quantity = 1 } // Kệ tủ gỗ trang trí 5 tầng (5.200.000)
        }
            };
            order15.TotalAmount = CalculateTotal(order15.OrderDetails.ToList(), order15.CustomerId); // 5,200,000 * (1 - 0.15) = 4,420,000
            orders.Add(order15);

            // Đơn hàng 16: Customer 5 (Standard - Vũ Hải Yến) - Pending
            var order16 = new Order
            {
                CustomerId = 5,
                OrderDate = new DateTime(2024, 11, 29),
                Status = OrderStatus.Pending,
                ShippingAddress = "99 Cộng Hòa, P.13, Quận Tân Bình",
                ShippingPhone = "0905556677",
                OrderDetails = new List<OrderDetail>
        {
            new OrderDetail { ProductId = 1, UnitPrice = productPrices[1], Quantity = 1 }, // Bàn trà hình Ovan 2 tầng (399.000)
            new OrderDetail { ProductId = 29, UnitPrice = productPrices[29], Quantity = 1 } // Ghế đôn chibi decor phòng ngủ (190.000)
        }
            };
            order16.TotalAmount = CalculateTotal(order16.OrderDetails.ToList(), order16.CustomerId); // 589,000 * (1 - 0.00) = 589,000
            orders.Add(order16);

            // Đơn hàng 17: Customer 6 (Silver - Ngô Trọng Nghĩa) - Shipping
            var order17 = new Order
            {
                CustomerId = 6,
                OrderDate = new DateTime(2024, 11, 26),
                Status = OrderStatus.Shipping,
                ShippingAddress = "65 Điện Biên Phủ, P.22, Quận Bình Thạnh",
                ShippingPhone = "0906667788",
                OrderDetails = new List<OrderDetail>
        {
            new OrderDetail { ProductId = 7, UnitPrice = productPrices[7], Quantity = 1 } // Bộ bàn ăn tròn và 4 ghế sừng trâu (5.200.000)
        }
            };
            order17.TotalAmount = CalculateTotal(order17.OrderDetails.ToList(), order17.CustomerId); // 5,200,000 * (1 - 0.05) = 4,940,000
            orders.Add(order17);

            // Đơn hàng 18: Customer 30 (Silver - Đinh Công Minh) - Delivered
            var order18 = new Order
            {
                CustomerId = 30,
                OrderDate = new DateTime(2024, 09, 25),
                Status = OrderStatus.Delivered,
                ShippingAddress = "180 Đinh Tiên Hoàng, P. Đa Kao, Quận 1",
                ShippingPhone = "0930001122",
                OrderDetails = new List<OrderDetail>
        {
            new OrderDetail { ProductId = 2, UnitPrice = productPrices[2], Quantity = 1 }, // Bàn sofa gỗ nhỏ có hộc để đồ (4.500.000)
            new OrderDetail { ProductId = 27, UnitPrice = productPrices[27], Quantity = 1 } // Bộ ghế sofa bí ngô (6.000.000)
        }
            };
            order18.TotalAmount = CalculateTotal(order18.OrderDetails.ToList(), order18.CustomerId); // 10,500,000 * (1 - 0.05) = 9,975,000
            orders.Add(order18);

            // Đơn hàng 19: Customer 33 (Gold - Kiều Thị Loan) - Confirmed
            var order19 = new Order
            {
                CustomerId = 33,
                OrderDate = new DateTime(2024, 11, 28),
                Status = OrderStatus.Confirmed,
                ShippingAddress = "45 Nguyễn Oanh, P.10, Quận Gò Vấp",
                ShippingPhone = "0933334455",
                OrderDetails = new List<OrderDetail>
        {
            new OrderDetail { ProductId = 43, UnitPrice = productPrices[43], Quantity = 1 }, // Giường ngủ tích hợp ngăn kéo và kệ (1.850.000)
        }
            };
            order19.TotalAmount = CalculateTotal(order19.OrderDetails.ToList(), order19.CustomerId); // 1,850,000 * (1 - 0.10) = 1,665,000
            orders.Add(order19);

            // Đơn hàng 20: Customer 40 (Diamond - Đào Tuấn Minh) - Picking
            var order20 = new Order
            {
                CustomerId = 40,
                OrderDate = new DateTime(2024, 11, 27),
                Status = OrderStatus.Picking,
                ShippingAddress = "25 Trần Quang Khải, P. Tân Định, Quận 1",
                ShippingPhone = "0940001122",
                CustomerNote = "Cần giao gấp trong sáng mai.",
                OrderDetails = new List<OrderDetail>
        {
            new OrderDetail { ProductId = 16, UnitPrice = productPrices[16], Quantity = 1 }, // Bàn console trang trí gỗ cao cấp (6.500.000)
            new OrderDetail { ProductId = 18, UnitPrice = productPrices[18], Quantity = 1 } // Bàn console trang trí chân inox mạ vàng (3.800.000)
        }
            };
            order20.TotalAmount = CalculateTotal(order20.OrderDetails.ToList(), order20.CustomerId); // 10,300,000 * (1 - 0.15) = 8,755,000
            orders.Add(order20);

            // Đơn hàng 21: Customer 3 (Diamond - Phạm Thị Mai) - Delivered
            var order21 = new Order
            {
                CustomerId = 3,
                OrderDate = new DateTime(2024, 08, 01),
                Status = OrderStatus.Delivered,
                ShippingAddress = "78 Cao Thắng, P.12, Quận 10",
                ShippingPhone = "0903334455",
                OrderDetails = new List<OrderDetail>
        {
            new OrderDetail { ProductId = 19, UnitPrice = productPrices[19], Quantity = 1 }, // Bàn trang điểm kèm gương và ngăn kéo (3.500.000)
            new OrderDetail { ProductId = 20, UnitPrice = productPrices[20], Quantity = 1 } // Bàn trang điểm mini bọc da màu hồng (3.800.000)
        }
            };
            order21.TotalAmount = CalculateTotal(order21.OrderDetails.ToList(), order21.CustomerId); // 7,300,000 * (1 - 0.15) = 6,205,000
            orders.Add(order21);

            // Đơn hàng 22: Customer 10 (Silver - Dương Quang Huy) - Confirmed
            var order22 = new Order
            {
                CustomerId = 10,
                OrderDate = new DateTime(2024, 11, 29),
                Status = OrderStatus.Confirmed,
                ShippingAddress = "45 Nguyễn Trãi, P. Bến Thành, Quận 1",
                ShippingPhone = "0910001122",
                OrderDetails = new List<OrderDetail>
        {
            new OrderDetail { ProductId = 60, UnitPrice = productPrices[60], Quantity = 1 } // Tủ giày gỗ 3 tầng (2.800.000)
        }
            };
            order22.TotalAmount = CalculateTotal(order22.OrderDetails.ToList(), order22.CustomerId); // 2,800,000 * (1 - 0.05) = 2,660,000
            orders.Add(order22);

            // Đơn hàng 23: Customer 38 (Silver - Phạm Gia Kiệt) - Delivered
            var order23 = new Order
            {
                CustomerId = 38,
                OrderDate = new DateTime(2024, 03, 15),
                Status = OrderStatus.Delivered,
                ShippingAddress = "70 Sư Vạn Hạnh, P.13, Quận 10",
                ShippingPhone = "0938889900",
                OrderDetails = new List<OrderDetail>
        {
            new OrderDetail { ProductId = 10, UnitPrice = productPrices[10], Quantity = 1 }, // Bàn làm việc di động điều chỉnh độ cao (2.400.000)
            new OrderDetail { ProductId = 11, UnitPrice = productPrices[11], Quantity = 1 } // Bàn làm việc kết hợp giá sách (1.950.000)
        }
            };
            order23.TotalAmount = CalculateTotal(order23.OrderDetails.ToList(), order23.CustomerId); // 4,350,000 * (1 - 0.05) = 4,132,500
            orders.Add(order23);

            // Đơn hàng 24: Customer 44 (Standard - Hoàng Minh Trí) - Pending
            var order24 = new Order
            {
                CustomerId = 44,
                OrderDate = new DateTime(2024, 11, 30),
                Status = OrderStatus.Pending,
                ShippingAddress = "115 Bùi Thị Xuân, P. Phạm Ngũ Lão, Quận 1",
                ShippingPhone = "0944445566",
                OrderDetails = new List<OrderDetail>
        {
            new OrderDetail { ProductId = 57, UnitPrice = productPrices[57], Quantity = 4 }, // Đèn rọi gắn tường đọc sách (230.000)
        }
            };
            order24.TotalAmount = CalculateTotal(order24.OrderDetails.ToList(), order24.CustomerId); // 920,000 * (1 - 0.00) = 920,000
            orders.Add(order24);

            // Đơn hàng 25: Customer 12 (Diamond - Đinh Ngọc Hà) - Delivered
            var order25 = new Order
            {
                CustomerId = 12,
                OrderDate = new DateTime(2023, 03, 01),
                Status = OrderStatus.Delivered,
                ShippingAddress = "113 Trần Hưng Đạo, P.6, Quận 5",
                ShippingPhone = "0912223344",
                OrderDetails = new List<OrderDetail>
        {
            new OrderDetail { ProductId = 45, UnitPrice = productPrices[45], Quantity = 1 } // Giường ngủ bệt kiểu Nhật (4.250.000)
        }
            };
            order25.TotalAmount = CalculateTotal(order25.OrderDetails.ToList(), order25.CustomerId); // 4,250,000 * (1 - 0.15) = 3,612,500
            orders.Add(order25);

            // Đơn hàng 26: Customer 29 (Gold - Phan Ái Linh) - Delivered
            var order26 = new Order
            {
                CustomerId = 29,
                OrderDate = new DateTime(2024, 06, 05),
                Status = OrderStatus.Delivered,
                ShippingAddress = "300 Cách Mạng Tháng 8, P.10, Quận 3",
                ShippingPhone = "0929990011",
                OrderDetails = new List<OrderDetail>
        {
            new OrderDetail { ProductId = 25, UnitPrice = productPrices[25], Quantity = 1 } // Ghế sofa băng dài (5.500.000)
        }
            };
            order26.TotalAmount = CalculateTotal(order26.OrderDetails.ToList(), order26.CustomerId); // 5,500,000 * (1 - 0.10) = 4,950,000
            orders.Add(order26);

            // Đơn hàng 27: Customer 46 (Standard - Lý Minh Triết) - Shipping
            var order27 = new Order
            {
                CustomerId = 46,
                OrderDate = new DateTime(2024, 11, 28),
                Status = OrderStatus.Shipping,
                ShippingAddress = "165 Vạn Kiếp, P.3, Quận Bình Thạnh",
                ShippingPhone = "0946667788",
                OrderDetails = new List<OrderDetail>
        {
            new OrderDetail { ProductId = 6, UnitPrice = productPrices[6], Quantity = 1 }, // Bàn ăn thông minh gấp gọn (915.000)
            new OrderDetail { ProductId = 30, UnitPrice = productPrices[30], Quantity = 1 } // Ghế đẩu mini có kệ ở dưới (220.000)
        }
            };
            order27.TotalAmount = CalculateTotal(order27.OrderDetails.ToList(), order27.CustomerId); // 1,135,000 * (1 - 0.00) = 1,135,000
            orders.Add(order27);

            // Đơn hàng 28: Customer 32 (Standard - Tăng Minh Nhật) - Pending
            var order28 = new Order
            {
                CustomerId = 32,
                OrderDate = new DateTime(2024, 11, 30),
                Status = OrderStatus.Pending,
                ShippingAddress = "66 Nguyễn Văn Linh, P. Tân Phong, Quận 7",
                ShippingPhone = "0932223344",
                CustomerNote = "Gọi trước 30p khi giao hàng.",
                OrderDetails = new List<OrderDetail>
        {
            new OrderDetail { ProductId = 46, UnitPrice = productPrices[46], Quantity = 1 } // Giường ngủ gỗ trắng nhỏ có ngăn kéo (990.000)
        }
            };
            order28.TotalAmount = CalculateTotal(order28.OrderDetails.ToList(), order28.CustomerId); // 990,000 * (1 - 0.00) = 990,000
            orders.Add(order28);

            // Đơn hàng 29: Customer 7 (Standard - Huỳnh Ngọc Diệp) - Cancelled
            var order29 = new Order
            {
                CustomerId = 7,
                OrderDate = new DateTime(2024, 03, 01),
                Status = OrderStatus.Cancelled,
                CancelReason = "Tìm được sản phẩm tương tự với giá tốt hơn.",
                CancelledAt = new DateTime(2024, 03, 02),
                CancelledBy = "Customer",
                ShippingAddress = "1A Phạm Văn Đồng, P.3, Quận Gò Vấp",
                ShippingPhone = "0907778899",
                OrderDetails = new List<OrderDetail>
        {
            new OrderDetail { ProductId = 56, UnitPrice = productPrices[56], Quantity = 1 } // Đèn ngủ cây để phòng ngủ (1.680.000)
        }
            };
            order29.TotalAmount = CalculateTotal(order29.OrderDetails.ToList(), order29.CustomerId); // 1,680,000 * (1 - 0.00) = 1,680,000
            orders.Add(order29);

            // Đơn hàng 30: Customer 21 (Silver - Nguyễn Minh Quân) - Delivered
            var order30 = new Order
            {
                CustomerId = 21,
                OrderDate = new DateTime(2024, 01, 15),
                Status = OrderStatus.Delivered,
                ShippingAddress = "35 Mạc Đĩnh Chi, P. Đa Kao, Quận 1",
                ShippingPhone = "0921112233",
                OrderDetails = new List<OrderDetail>
        {
            new OrderDetail { ProductId = 50, UnitPrice = productPrices[50], Quantity = 1 }, // Kệ tivi vân gỗ tự nhiên với 4 ngăn kéo (2.990.000)
            new OrderDetail { ProductId = 36, UnitPrice = productPrices[36], Quantity = 1 } // Kệ tủ trang trí phòng khách gỗ cao su (3.800.000)
        }
            };
            order30.TotalAmount = CalculateTotal(order30.OrderDetails.ToList(), order30.CustomerId); // 6,790,000 * (1 - 0.05) = 6,450,500
            orders.Add(order30);

            // --- TẠO 50 ĐƠN HÀNG BỔ SUNG (31-80) TRONG NĂM 2025 ---

            // Các khách hàng VIP (dựa trên TotalSpent)
            var highOrderCustomers = new List<int> { 3, 8, 12, 20, 25, 28, 40, 50, 9, 16, 23, 26, 29, 33, 43, 47, 48 };
            var allProductIds = Enumerable.Range(1, 60).ToList();
            var random = new Random();

            DateTime startDate = new DateTime(2025, 1, 1);
            DateTime endDate = new DateTime(2025, 12, 5);

            for (int i = 31; i <= 80; i++)
            {
                int customerId = highOrderCustomers[random.Next(highOrderCustomers.Count)];

                // Cần đảm bảo có chiết khấu cho khách hàng này (phòng khi HighOrderCustomers list bị chỉnh sửa)
                decimal discountRate = customerDiscounts.ContainsKey(customerId) ? customerDiscounts[customerId] : 0m;

                int range = (endDate - startDate).Days;
                DateTime orderDate = startDate.AddDays(random.Next(range));

                OrderStatus status;
                if (orderDate > endDate.AddMonths(-1))
                {
                    status = (OrderStatus)random.Next(0, 4); // Pending, Confirmed, Picking, Shipping
                }
                else
                {
                    status = (OrderStatus)random.Next(3, 6); // Shipping, Delivered, Cancelled
                }

                var newOrder = new Order
                {
                    CustomerId = customerId,
                    OrderDate = orderDate,
                    Status = status,
                    ShippingAddress = "Địa chỉ ngẫu nhiên: P." + random.Next(1, 15) + ", Q." + random.Next(1, 12),
                    ShippingPhone = "09" + random.Next(10000000, 99999999),
                    InternalNote = (status == OrderStatus.Cancelled ? "Kiểm tra lý do hủy." : null),
                    CancelReason = (status == OrderStatus.Cancelled ? "Hết hàng hoặc Khách hàng hủy." : null),
                    CancelledAt = (status == OrderStatus.Cancelled ? (DateTime?)orderDate.AddDays(random.Next(1, 3)) : null),
                    CancelledBy = (status == OrderStatus.Cancelled ? (random.Next(0, 2) == 0 ? "Customer" : "Admin") : null),
                    OrderDetails = new List<OrderDetail>()
                };

                decimal subTotal = 0m;
                int numProducts = random.Next(1, 4);
                for (int j = 0; j < numProducts; j++)
                {
                    int productId = allProductIds[random.Next(allProductIds.Count)];
                    if (newOrder.OrderDetails.Any(d => d.ProductId == productId)) continue;

                    int quantity = random.Next(1, 3);
                    decimal unitPrice = productPrices.ContainsKey(productId) ? productPrices[productId] : 1000000m; // Fallback price

                    newOrder.OrderDetails.Add(new OrderDetail
                    {
                        ProductId = productId,
                        UnitPrice = unitPrice,
                        Quantity = quantity
                    });
                    subTotal += (unitPrice * quantity);
                }

                // 🚀 ÁP DỤNG CHIẾT KHẤU THÀNH VIÊN VÀO TOTAL AMOUNT CUỐI CÙNG
                newOrder.TotalAmount = subTotal * (1m - discountRate);
                orders.Add(newOrder);
            }

            // Gắn ID thủ công cho OrderDetails
            foreach (var order in orders)
            {
                if (order.OrderDetails != null)
                {
                    foreach (var detail in order.OrderDetails)
                    {
                        // Vì Order và OrderDetails là Navigation Property List,
                        // EF Core sẽ tự động gán ID và liên kết khi AddRange(orders).
                        // Ta chỉ cần gán OrderDetails vào list orderDetails tổng:
                        orderDetails.Add(detail);
                    }
                }
            }

            return (orders, orderDetails);
        }
    }
}
