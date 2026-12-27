using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using SportsBooking.Api.Contracts;
using SportsBooking.Api.Data;
using SportsBooking.Api.Modules.Bookings.Domain;

namespace SportsBooking.Api.Modules.Bookings.Services;

public class BookingService(
    AppDbContext db,
    IConfiguration configuration)
{
    public async Task<List<AvailableSlotDto>> GetAvailableSlotsAsync(Guid courtId, DateOnly date)
    {
        var courtExists = await db.Courts.AnyAsync(x => x.Id == courtId && x.Status == "ACTIVE");
        if (!courtExists) return [];

        var now = DateTime.UtcNow;
        var reservedIds = await db.SlotReservations
            .Where(x => x.CourtId == courtId && x.BookingDate == date)
            .Where(x => x.Status == ReservationStatuses.Confirmed ||
                        (x.Status == ReservationStatuses.Held && x.ExpiresAt > now))
            .Select(x => x.SlotId)
            .ToListAsync();

        var blocks = await db.CourtBlocks
            .Where(x => x.CourtId == courtId && x.BookingDate == date)
            .Select(x => x.SlotId)
            .ToListAsync();
        var blockWholeDay = blocks.Any(x => x == null);
        var blockedSlotIds = blocks.Where(x => x.HasValue).Select(x => x!.Value).ToList();

        var timeSlots = await db.TimeSlots
            .Where(x => x.IsActive)
            .OrderBy(x => x.StartTime)
            .ToListAsync();

        return timeSlots.Select(x => new AvailableSlotDto(
            x.Id,
            x.StartTime.ToString("HH:mm"),
            x.EndTime.ToString("HH:mm"),
            !reservedIds.Contains(x.Id) && !blockWholeDay && !blockedSlotIds.Contains(x.Id))).ToList();
    }

    public async Task<(BookingDto? Data, string? Error)> CreateAsync(Guid userId, CreateBookingRequest request)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        if (request.BookingDate < today)
            return (null, "Không thể đặt sân cho ngày đã qua.");

        var court = await db.Courts.FirstOrDefaultAsync(x => x.Id == request.CourtId && x.Status == "ACTIVE");
        if (court is null) return (null, "Sân không tồn tại hoặc đang ngừng hoạt động.");

        var slot = await db.TimeSlots.FirstOrDefaultAsync(x => x.Id == request.SlotId && x.IsActive);
        if (slot is null) return (null, "Khung giờ không hợp lệ.");

        var isBlocked = await db.CourtBlocks.AnyAsync(x =>
            x.CourtId == request.CourtId &&
            x.BookingDate == request.BookingDate &&
            (x.SlotId == null || x.SlotId == request.SlotId));
        if (isBlocked) return (null, "Sân hoặc khung giờ đã được khóa để bảo trì.");

        decimal totalPrice;
        try { totalPrice = BookingPricing.Calculate(court.PricePerHour, slot.StartTime, slot.EndTime); }
        catch (ArgumentException) { return (null, "Khung giờ có cấu hình không hợp lệ."); }

        var holdMinutes = configuration.GetValue<int?>("Booking:HoldMinutes") ?? 5;
        var now = DateTime.UtcNow;
        var expiresAt = now.AddMinutes(Math.Clamp(holdMinutes, 1, 30));
        var booking = new Booking
        {
            Code = $"BK{DateTime.UtcNow:yyyyMMddHHmmss}{Random.Shared.Next(100, 999)}",
            UserId = userId,
            CourtId = court.Id,
            SlotId = slot.Id,
            BookingDate = request.BookingDate,
            Status = BookingStatuses.Held,
            TotalPrice = totalPrice,
            CreatedAt = now,
            HoldExpiresAt = expiresAt
        };

        await using var transaction = await db.Database.BeginTransactionAsync();
        try
        {
            // Giải phóng bản ghi HELD đã hết hạn trước khi tạo lượt giữ chỗ mới.
            await db.SlotReservations
                .Where(x => x.CourtId == request.CourtId &&
                            x.BookingDate == request.BookingDate &&
                            x.SlotId == request.SlotId &&
                            x.Status == ReservationStatuses.Held &&
                            x.ExpiresAt <= now)
                .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.Status, ReservationStatuses.Expired));

            db.Bookings.Add(booking);
            db.SlotReservations.Add(new SlotReservation
            {
                BookingId = booking.Id,
                CourtId = request.CourtId,
                BookingDate = request.BookingDate,
                SlotId = request.SlotId,
                Status = ReservationStatuses.Held,
                ExpiresAt = expiresAt
            });

            await db.SaveChangesAsync();

            db.OutboxMessages.Add(new OutboxMessage
            {
                EventType = "BOOKING_HELD",
                Payload = JsonSerializer.Serialize(new NotificationPayload(
                    userId, "Đã giữ chỗ thành công",
                    $"Yêu cầu {booking.Code} được giữ trong 5 phút. Vui lòng hoàn tất thanh toán mô phỏng.")),
                CreatedAt = now
            });
            await db.SaveChangesAsync();
            await transaction.CommitAsync();

            var saved = await GetBookingEntityAsync(booking.Id);
            return (saved is null ? null : Map(saved), null);
        }
        catch (DbUpdateException ex) when (IsUniqueViolation(ex))
        {
            await transaction.RollbackAsync();
            return (null, "Khung giờ vừa được khách hàng khác giữ hoặc đặt. Vui lòng chọn khung giờ khác.");
        }
    }

    public async Task<List<BookingDto>> GetMineAsync(Guid userId)
    {
        var items = await QueryBookings()
            .Where(x => x.UserId == userId)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync();
        return items.Select(Map).ToList();
    }

    public async Task<List<BookingDto>> GetAllAsync()
    {
        var items = await QueryBookings().OrderByDescending(x => x.CreatedAt).ToListAsync();
        return items.Select(Map).ToList();
    }

    public async Task<(BookingDto? Data, string? Error)> ConfirmMockPaymentAsync(
        Guid bookingId, Guid userId, bool canManage)
    {
        var booking = await db.Bookings.FirstOrDefaultAsync(x => x.Id == bookingId);
        if (booking is null) return (null, "Không tìm thấy lượt đặt sân.");
        if (!canManage && booking.UserId != userId) return (null, "Bạn không có quyền thanh toán lượt đặt này.");
        if (booking.Status == BookingStatuses.Confirmed)
        {
            var already = await GetBookingEntityAsync(bookingId);
            return (already is null ? null : Map(already), null);
        }
        if (booking.Status != BookingStatuses.Held || booking.HoldExpiresAt <= DateTime.UtcNow)
            return (null, "Lượt giữ chỗ đã hết hạn hoặc không còn ở trạng thái chờ thanh toán.");

        await using var transaction = await db.Database.BeginTransactionAsync();
        var now = DateTime.UtcNow;

        var changed = await db.SlotReservations
            .Where(x => x.BookingId == bookingId &&
                        x.Status == ReservationStatuses.Held &&
                        x.ExpiresAt > now)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(x => x.Status, ReservationStatuses.Confirmed)
                .SetProperty(x => x.ExpiresAt, (DateTime?)null));

        if (changed == 0)
        {
            await transaction.RollbackAsync();
            return (null, "Không thể xác nhận vì lượt giữ chỗ đã hết hạn hoặc khung giờ không còn hợp lệ.");
        }

        booking.Status = BookingStatuses.Confirmed;
        booking.HoldExpiresAt = null;
        db.Payments.Add(new Payment
        {
            BookingId = bookingId,
            Amount = booking.TotalPrice,
            Method = "MOCK",
            Status = "SUCCEEDED",
            ProviderTransactionId = $"MOCK-{Guid.NewGuid():N}",
            CreatedAt = now
        });
        db.OutboxMessages.Add(new OutboxMessage
        {
            EventType = "BOOKING_CONFIRMED",
            Payload = JsonSerializer.Serialize(new NotificationPayload(
                booking.UserId, "Đặt sân thành công",
                $"Lịch đặt {booking.Code} đã được xác nhận. Chúc bạn có buổi chơi vui vẻ!")),
            CreatedAt = now
        });

        await db.SaveChangesAsync();
        await transaction.CommitAsync();

        var confirmed = await GetBookingEntityAsync(bookingId);
        return (confirmed is null ? null : Map(confirmed), null);
    }

    public async Task<(bool Success, string? Error)> CancelAsync(Guid bookingId, Guid userId, bool canManage)
    {
        var booking = await db.Bookings.FirstOrDefaultAsync(x => x.Id == bookingId);
        if (booking is null) return (false, "Không tìm thấy lượt đặt sân.");
        if (!canManage && booking.UserId != userId) return (false, "Bạn không có quyền hủy lượt đặt này.");
        if (booking.Status is BookingStatuses.Cancelled or BookingStatuses.Expired or BookingStatuses.Failed)
            return (false, "Lượt đặt này đã kết thúc, không thể hủy.");

        await using var transaction = await db.Database.BeginTransactionAsync();
        booking.Status = BookingStatuses.Cancelled;
        booking.HoldExpiresAt = null;

        await db.SlotReservations
            .Where(x => x.BookingId == bookingId &&
                        (x.Status == ReservationStatuses.Held || x.Status == ReservationStatuses.Confirmed))
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(x => x.Status, ReservationStatuses.Cancelled)
                .SetProperty(x => x.ExpiresAt, (DateTime?)null));

        db.OutboxMessages.Add(new OutboxMessage
        {
            EventType = "BOOKING_CANCELLED",
            Payload = JsonSerializer.Serialize(new NotificationPayload(
                booking.UserId, "Lịch đặt đã được hủy",
                $"Lượt đặt {booking.Code} đã được hủy.")),
            CreatedAt = DateTime.UtcNow
        });

        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return (true, null);
    }

    private IQueryable<Booking> QueryBookings() =>
        db.Bookings
            .Include(x => x.Court)
            .Include(x => x.TimeSlot)
            .Include(x => x.User);

    private Task<Booking?> GetBookingEntityAsync(Guid id) =>
        QueryBookings().FirstOrDefaultAsync(x => x.Id == id);

    private static BookingDto Map(Booking x) => new(
        x.Id,
        x.Code,
        x.CourtId,
        x.Court?.Name ?? "",
        x.SlotId,
        x.TimeSlot is null ? "" : $"{x.TimeSlot.StartTime:HH:mm} - {x.TimeSlot.EndTime:HH:mm}",
        x.BookingDate,
        x.Status,
        x.TotalPrice,
        x.CreatedAt,
        x.HoldExpiresAt,
        x.User?.FullName ?? "",
        x.User?.Email ?? "");

    private static bool IsUniqueViolation(DbUpdateException ex) =>
        ex.InnerException is PostgresException pg && pg.SqlState == PostgresErrorCodes.UniqueViolation;
}
