using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SportsBooking.Api.Modules.Bookings.Services;

namespace SportsBooking.Api.Modules.Payments.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class PaymentsController(BookingService bookings) : ControllerBase
{
    // Thanh toán mô phỏng phục vụ demo học phần; chưa kết nối ngân hàng/cổng thanh toán thật.
    [HttpPost("mock/{bookingId:guid}/success")]
    public async Task<IActionResult> MockSuccess(Guid bookingId)
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var canManage = User.IsInRole("CourtManager") || User.IsInRole("Administrator");
        var result = await bookings.ConfirmMockPaymentAsync(bookingId, userId, canManage);
        if (result.Error is not null) return BadRequest(new { message = result.Error });
        return Ok(result.Data);
    }
}
