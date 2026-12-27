using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SportsBooking.Api.Contracts;
using SportsBooking.Api.Data;

namespace SportsBooking.Api.Modules.Administration.Controllers;

[ApiController]
[Authorize(Roles = "Administrator")]
[Route("api/[controller]")]
public class UsersController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var users = await db.Users.AsNoTracking()
            .OrderBy(x => x.FullName)
            .Select(x => new UserDto(x.Id, x.FullName, x.Email, x.Role))
            .ToListAsync();
        return Ok(users);
    }
}
