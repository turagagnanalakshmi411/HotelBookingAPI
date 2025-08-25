using System.Data.Common;
using System.IO;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Waracle.HotelBooking.Infrastructure.Data;

namespace Waracle.HotelBooking.Api.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/admin")]
public class AdminController : ControllerBase
{
    private readonly AppDbContext _ctx;
    private readonly ILogger<AdminController> _logger;

    public AdminController(AppDbContext ctx, ILogger<AdminController> logger)
    {
        _ctx = ctx;
        _logger = logger;
    }

    [HttpPost("reset")]
    public async Task<IActionResult> Reset(CancellationToken ct)
    {
        try
        {
            // Remove all data from tables (order matters for FKs)
            _ctx.Bookings.RemoveRange(_ctx.Bookings);
            _ctx.Rooms.RemoveRange(_ctx.Rooms);
            _ctx.Hotels.RemoveRange(_ctx.Hotels);

            await _ctx.SaveChangesAsync(ct);

            return Ok(new { message = "All data cleared. Ready for seeding." });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = ex.Message });
        }
    }




    [HttpPost("seed")]
    public async Task<IActionResult> Seed(CancellationToken ct)
    {
        try
        {
            await Waracle.HotelBooking.Infrastructure.Seed.Seeder.SeedAsync(_ctx, ct);
            return Ok(new { message = "Database seeded" });
        }
        catch (OperationCanceledException)
        {
            return BadRequest(new { code = "REQUEST_CANCELLED", error = "The request was cancelled." });
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "DbUpdateException during seed.");
            return StatusCode(500, new { code = "DB_ERROR", error = ex.Message });
        }
        catch (DbException ex)
        {
            _logger.LogError(ex, "DbException during seed.");
            return StatusCode(500, new { code = "DB_ERROR", error = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogError(ex, "InvalidOperation during seed.");
            return BadRequest(new { code = "INVALID_OPERATION", error = ex.Message });
        }
        catch (TimeoutException)
        {
            return StatusCode(504, new { code = "TIMEOUT", error = "Database operation timed out." });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error during seed.");
            return StatusCode(500, new { code = "INTERNAL_SERVER_ERROR", error = "An unexpected error occurred." });
        }
    }
}
