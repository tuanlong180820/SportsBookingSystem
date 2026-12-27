using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SportsBooking.Api.Contracts;
using SportsBooking.Api.Data;
using SportsBooking.Api.Modules.Bookings.Services;

namespace SportsBooking.Api.Modules.Schedules.Controllers;

[ApiController]
[Route("api/[controller]")]
public class SchedulesController(BookingService bookings, AppDbContext db) : ControllerBase
{
    [HttpGet("available")]
    public async Task<IActionResult> GetAvailable([FromQuery] Guid courtId, [FromQuery] DateOnly date)
    {
        if (courtId == Guid.Empty) return BadRequest(new { message = "courtId không hợp lệ." });
        var slots = await bookings.GetAvailableSlotsAsync(courtId, date);
        return Ok(slots);
    }

    [HttpGet("slots")]
    public async Task<IActionResult> GetSlots()
    {
        var items = await db.TimeSlots.AsNoTracking()
            .OrderBy(x => x.StartTime)
            .ToListAsync();

        return Ok(items.Select(x => new TimeSlotDto(
            x.Id, x.StartTime.ToString("HH:mm"), x.EndTime.ToString("HH:mm"), x.IsActive)));
    }

    [HttpPost("slots")]
    [Authorize(Roles = "CourtManager,Administrator")]
    public async Task<IActionResult> CreateSlot(TimeSlotRequest request)
    {
        if (request.EndTime <= request.StartTime)
            return BadRequest(new { message = "Giờ kết thúc phải sau giờ bắt đầu." });

        var overlaps = await db.TimeSlots.AnyAsync(x => x.IsActive &&
            request.StartTime < x.EndTime && request.EndTime > x.StartTime);
        if (overlaps)
            return Conflict(new { message = "Khung giờ bị chồng lấn với một khung giờ đang hoạt động." });

        var slot = new TimeSlot { StartTime = request.StartTime, EndTime = request.EndTime, IsActive = true };
        db.TimeSlots.Add(slot);
        await db.SaveChangesAsync();
        return Ok(new TimeSlotDto(slot.Id, slot.StartTime.ToString("HH:mm"), slot.EndTime.ToString("HH:mm"), slot.IsActive));
    }

    [HttpPut("slots/{id:guid}")]
    [Authorize(Roles = "CourtManager,Administrator")]
    public async Task<IActionResult> UpdateSlot(Guid id, TimeSlotRequest request)
    {
        if (request.EndTime <= request.StartTime)
            return BadRequest(new { message = "Giờ kết thúc phải sau giờ bắt đầu." });

        var slot = await db.TimeSlots.FirstOrDefaultAsync(x => x.Id == id);
        if (slot is null) return NotFound(new { message = "Không tìm thấy khung giờ." });

        var overlaps = await db.TimeSlots.AnyAsync(x => x.Id != id && x.IsActive &&
            request.StartTime < x.EndTime && request.EndTime > x.StartTime);
        if (overlaps)
            return Conflict(new { message = "Khung giờ bị chồng lấn với một khung giờ đang hoạt động." });

        var hasActiveReservation = await db.SlotReservations.AnyAsync(x =>
            x.SlotId == id && (x.Status == ReservationStatuses.Held || x.Status == ReservationStatuses.Confirmed));
        if (hasActiveReservation)
            return Conflict(new { message = "Không thể sửa khung giờ đang có lượt giữ chỗ hoặc đã xác nhận." });

        slot.StartTime = request.StartTime;
        slot.EndTime = request.EndTime;
        await db.SaveChangesAsync();
        return Ok(new TimeSlotDto(slot.Id, slot.StartTime.ToString("HH:mm"), slot.EndTime.ToString("HH:mm"), slot.IsActive));
    }

    [HttpDelete("slots/{id:guid}")]
    [Authorize(Roles = "CourtManager,Administrator")]
    public async Task<IActionResult> DeactivateSlot(Guid id)
    {
        var slot = await db.TimeSlots.FirstOrDefaultAsync(x => x.Id == id);
        if (slot is null) return NotFound(new { message = "Không tìm thấy khung giờ." });

        var hasActiveReservation = await db.SlotReservations.AnyAsync(x =>
            x.SlotId == id && (x.Status == ReservationStatuses.Held || x.Status == ReservationStatuses.Confirmed));
        if (hasActiveReservation)
            return Conflict(new { message = "Không thể khóa khung giờ đang có lượt giữ chỗ hoặc đã xác nhận." });

        slot.IsActive = false;
        await db.SaveChangesAsync();
        return Ok(new { message = "Đã ngừng sử dụng khung giờ." });
    }

    [HttpGet("blocks")]
    [Authorize(Roles = "CourtManager,Administrator")]
    public async Task<IActionResult> GetBlocks([FromQuery] Guid? courtId, [FromQuery] DateOnly? date)
    {
        var query = db.CourtBlocks.AsNoTracking().Include(x => x.Court).AsQueryable();
        if (courtId.HasValue) query = query.Where(x => x.CourtId == courtId.Value);
        if (date.HasValue) query = query.Where(x => x.BookingDate == date.Value);

        var items = await query.OrderBy(x => x.BookingDate).ToListAsync();
        return Ok(items.Select(x => new CourtBlockDto(
            x.Id, x.CourtId, x.Court?.Name ?? "", x.BookingDate, x.SlotId, x.Reason)));
    }

    [HttpPost("blocks")]
    [Authorize(Roles = "CourtManager,Administrator")]
    public async Task<IActionResult> CreateBlock(CourtBlockRequest request)
    {
        var courtExists = await db.Courts.AnyAsync(x => x.Id == request.CourtId);
        if (!courtExists) return NotFound(new { message = "Không tìm thấy sân." });

        if (request.SlotId.HasValue &&
            !await db.TimeSlots.AnyAsync(x => x.Id == request.SlotId.Value))
            return BadRequest(new { message = "Khung giờ không tồn tại." });

        var activeBooking = await db.SlotReservations.AnyAsync(x =>
            x.CourtId == request.CourtId &&
            x.BookingDate == request.BookingDate &&
            (request.SlotId == null || x.SlotId == request.SlotId) &&
            (x.Status == ReservationStatuses.Held || x.Status == ReservationStatuses.Confirmed) &&
            (x.Status != ReservationStatuses.Held || x.ExpiresAt > DateTime.UtcNow));

        if (activeBooking)
            return Conflict(new { message = "Không thể khóa vì khung giờ đang có người giữ hoặc đã đặt." });

        var block = new CourtBlock
        {
            CourtId = request.CourtId,
            BookingDate = request.BookingDate,
            SlotId = request.SlotId,
            Reason = request.Reason.Trim()
        };
        db.CourtBlocks.Add(block);
        await db.SaveChangesAsync();

        var court = await db.Courts.FindAsync(block.CourtId);
        return Ok(new CourtBlockDto(block.Id, block.CourtId, court?.Name ?? "",
            block.BookingDate, block.SlotId, block.Reason));
    }

    [HttpDelete("blocks/{id:guid}")]
    [Authorize(Roles = "CourtManager,Administrator")]
    public async Task<IActionResult> RemoveBlock(Guid id)
    {
        var block = await db.CourtBlocks.FirstOrDefaultAsync(x => x.Id == id);
        if (block is null) return NotFound(new { message = "Không tìm thấy lịch khóa." });
        db.CourtBlocks.Remove(block);
        await db.SaveChangesAsync();
        return Ok(new { message = "Đã mở khóa sân/khung giờ." });
    }
}
