using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SportsBooking.Api.Contracts;
using SportsBooking.Api.Modules.Bookings.Services;

namespace SportsBooking.Api.Modules.Bookings.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class BookingsController(BookingService bookings) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Create(CreateBookingRequest request)
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var result = await bookings.CreateAsync(userId, request);
        if (result.Error is not null) return Conflict(new { message = result.Error });
        return StatusCode(StatusCodes.Status201Created, result.Data);
    }

    [HttpGet("mine")]
    public async Task<IActionResult> GetMine()
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        return Ok(await bookings.GetMineAsync(userId));
    }

    [HttpGet]
    [Authorize(Roles = "CourtManager,Administrator")]
    public async Task<IActionResult> GetAll() => Ok(await bookings.GetAllAsync());

    [HttpPost("{id:guid}/cancel")]
    public async Task<IActionResult> Cancel(Guid id)
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var canManage = User.IsInRole("CourtManager") || User.IsInRole("Administrator");
        var result = await bookings.CancelAsync(id, userId, canManage);
        if (!result.Success) return BadRequest(new { message = result.Error });
        return Ok(new { message = "Đã hủy lịch đặt." });
    }
}
