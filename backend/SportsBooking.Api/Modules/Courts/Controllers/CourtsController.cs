using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SportsBooking.Api.Contracts;
using SportsBooking.Api.Data;

namespace SportsBooking.Api.Modules.Courts.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CourtsController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> GetAll([FromQuery] bool includeInactive = false)
    {
        var query = db.Courts.AsNoTracking();
        if (!includeInactive || !(User.IsInRole(Roles.CourtManager) || User.IsInRole(Roles.Administrator)))
            query = query.Where(x => x.Status == "ACTIVE");

        var items = await query.OrderBy(x => x.Type).ThenBy(x => x.Name).ToListAsync();
        return Ok(items.Select(Map));
    }

    [HttpGet("{id:guid}")]
    [AllowAnonymous]
    public async Task<IActionResult> GetById(Guid id)
    {
        var item = await db.Courts.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (item is null) return NotFound(new { message = "Không tìm thấy sân." });
        return Ok(Map(item));
    }

    [HttpPost]
    [Authorize(Roles = "CourtManager,Administrator")]
    public async Task<IActionResult> Create(CourtRequest request)
    {
        var validation = ValidateCourt(request);
        if (validation is not null) return BadRequest(new { message = validation });

        var court = new Court
        {
            Name = request.Name.Trim(),
            Type = request.Type,
            Location = request.Location.Trim(),
            Description = request.Description.Trim(),
            PricePerHour = request.PricePerHour,
            Status = NormalizeStatus(request.Status)
        };
        db.Courts.Add(court);
        await db.SaveChangesAsync();
        return CreatedAtAction(nameof(GetById), new { id = court.Id }, Map(court));
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = "CourtManager,Administrator")]
    public async Task<IActionResult> Update(Guid id, CourtRequest request)
    {
        var validation = ValidateCourt(request);
        if (validation is not null) return BadRequest(new { message = validation });

        var court = await db.Courts.FirstOrDefaultAsync(x => x.Id == id);
        if (court is null) return NotFound(new { message = "Không tìm thấy sân." });

        court.Name = request.Name.Trim();
        court.Type = request.Type;
        court.Location = request.Location.Trim();
        court.Description = request.Description.Trim();
        court.PricePerHour = request.PricePerHour;
        court.Status = NormalizeStatus(request.Status);
        await db.SaveChangesAsync();
        return Ok(Map(court));
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "CourtManager,Administrator")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var court = await db.Courts.FirstOrDefaultAsync(x => x.Id == id);
        if (court is null) return NotFound(new { message = "Không tìm thấy sân." });

        // Xóa mềm để giữ lịch sử đặt sân.
        court.Status = "INACTIVE";
        await db.SaveChangesAsync();
        return Ok(new { message = "Đã ngừng hoạt động sân." });
    }

    private static string? ValidateCourt(CourtRequest request)
    {
        if (!new[] { "Football", "Badminton", "Tennis" }.Contains(request.Type))
            return "Loại sân phải là Football, Badminton hoặc Tennis.";
        if (request.PricePerHour < 0) return "Giá thuê không được âm.";
        if (string.IsNullOrWhiteSpace(request.Status) ||
            !new[] { "ACTIVE", "INACTIVE", "MAINTENANCE" }.Contains(request.Status.ToUpperInvariant()))
            return "Trạng thái sân không hợp lệ.";
        return null;
    }

    private static string NormalizeStatus(string status) => status.Trim().ToUpperInvariant();

    private static CourtDto Map(Court x) =>
        new(x.Id, x.Name, x.Type, x.Location, x.Description, x.PricePerHour, x.Status);
}
