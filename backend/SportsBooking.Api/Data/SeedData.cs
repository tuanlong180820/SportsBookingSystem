
using Microsoft.EntityFrameworkCore;

namespace SportsBooking.Api.Data;

public static class SeedData
{
    public static async Task InitializeAsync(
        AppDbContext db,
        bool seedDemoUsers = false)
    {
        // Only create demo accounts in Development.
        if (seedDemoUsers && !await db.Users.AnyAsync())
        {
            db.Users.AddRange(
                new AppUser
                {
                    FullName = "Quản trị viên",
                    Email = "admin@sports.local",
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin@123"),
                    Role = Roles.Administrator
                },
                new AppUser
                {
                    FullName = "Quản lý sân mẫu",
                    Email = "manager@sports.local",
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword("Manager@123"),
                    Role = Roles.CourtManager
                },
                new AppUser
                {
                    FullName = "Khách hàng mẫu",
                    Email = "customer@sports.local",
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword("Customer@123"),
                    Role = Roles.Customer
                });
        }

        if (!await db.TimeSlots.AnyAsync())
        {
            var slots = new List<TimeSlot>();

            for (var hour = 6; hour < 22; hour++)
            {
                slots.Add(new TimeSlot
                {
                    StartTime = new TimeOnly(hour, 0)
                });
            }

            db.TimeSlots.AddRange(slots);
        }

        if (!await db.Courts.AnyAsync())
        {
            db.Courts.AddRange(
                new Court
                {
                    Name = "Sân bóng đá mini 01",
                    Type = "Football",
                    Location = "Cơ sở trung tâm",
                    Description = "Sân cỏ nhân tạo, phù hợp đá 5–7 người.",
                    PricePerHour = 350000
                },
                new Court
                {
                    Name = "Sân bóng đá mini 02",
                    Type = "Football",
                    Location = "Cơ sở trung tâm",
                    Description = "Sân cỏ nhân tạo, có đèn chiếu sáng.",
                    PricePerHour = 320000
                },
                new Court
                {
                    Name = "Sân cầu lông 01",
                    Type = "Badminton",
                    Location = "Nhà thi đấu A",
                    Description = "Sàn tiêu chuẩn, có hệ thống chiếu sáng.",
                    PricePerHour = 80000
                },
                new Court
                {
                    Name = "Sân cầu lông 02",
                    Type = "Badminton",
                    Location = "Nhà thi đấu A",
                    Description = "Sân trong nhà, thoáng mát.",
                    PricePerHour = 80000
                },
                new Court
                {
                    Name = "Sân tennis 01",
                    Type = "Tennis",
                    Location = "Khu thể thao B",
                    Description = "Sân ngoài trời, mặt sân acrylic.",
                    PricePerHour = 180000
                },
                new Court
                {
                    Name = "Sân tennis 02",
                    Type = "Tennis",
                    Location = "Khu thể thao B",
                    Description = "Sân có khu vực nghỉ và ghế chờ.",
                    PricePerHour = 180000
                });
        }

        await db.SaveChangesAsync();
    }
}
