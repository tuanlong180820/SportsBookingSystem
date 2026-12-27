using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SportsBooking.Api.Contracts;
using SportsBooking.Api.Data;

namespace SportsBooking.Api.Modules.Notifications.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class NotificationsController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetMine()
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var items = await db.Notifications.AsNoTracking()
            .Where(x => x.UserId == userId)
            .OrderByDescending(x => x.CreatedAt)
            .Take(50)
            .Select(x => new NotificationDto(x.Id, x.Title, x.Message, x.IsRead, x.CreatedAt))
            .ToListAsync();
        return Ok(items);
    }

    [HttpPost("{id:guid}/read")]
    public async Task<IActionResult> MarkRead(Guid id)
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var item = await db.Notifications.FirstOrDefaultAsync(x => x.Id == id && x.UserId == userId);
        if (item is null) return NotFound(new { message = "Không tìm thấy thông báo." });
        item.IsRead = true;
        await db.SaveChangesAsync();
        return Ok(new { message = "Đã đánh dấu đã đọc." });
    }
}
