using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SportsBooking.Api.Contracts;
using SportsBooking.Api.Data;

namespace SportsBooking.Api.Modules.Reports.Controllers;

[ApiController]
[Authorize(Roles = "CourtManager,Administrator")]
[Route("api/[controller]")]
public class ReportsController(AppDbContext db) : ControllerBase
{
    [HttpGet("summary")]
    public async Task<IActionResult> Summary()
    {
        var totalCourts = await db.Courts.CountAsync();
        var activeCourts = await db.Courts.CountAsync(x => x.Status == "ACTIVE");
        var totalBookings = await db.Bookings.CountAsync();
        var confirmed = await db.Bookings.CountAsync(x => x.Status == BookingStatuses.Confirmed);
        var held = await db.Bookings.CountAsync(x => x.Status == BookingStatuses.Held);
        var revenue = await db.Payments
            .Where(x => x.Status == "SUCCEEDED")
            .SumAsync(x => (decimal?)x.Amount) ?? 0m;

        return Ok(new ReportSummaryDto(totalCourts, activeCourts, totalBookings, confirmed, held, revenue));
    }
}
