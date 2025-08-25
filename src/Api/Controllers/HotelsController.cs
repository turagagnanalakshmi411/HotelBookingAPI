using Microsoft.AspNetCore.Mvc;
using Waracle.HotelBooking.Application;

namespace Waracle.HotelBooking.Api.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/hotels")]
public class HotelsController : ControllerBase
{
    private readonly IQueryService _queries;
    public HotelsController(IQueryService queries) => _queries = queries;

    [HttpGet]
    public async Task<IActionResult> FindByName([FromQuery] string name, CancellationToken ct)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(name))
                return BadRequest(new { code = "VALIDATION_ERROR", error = "Query parameter 'name' is required." });

            var h = await _queries.FindHotelByNameAsync(name, ct);
            return h is null
                ? NotFound(new { code = "NOT_FOUND", error = $"Hotel with name '{name}' not found." })
                : Ok(h);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { code = "INVALID_ARGUMENT", error = ex.Message });
        }
        catch (TimeoutException ex)
        {
            return StatusCode(504, new { code = "TIMEOUT", error = ex.Message });
        }
        catch (OperationCanceledException)
        {
            return BadRequest(new { code = "REQUEST_CANCELLED", error = "The request was cancelled." });
        }
        catch (Exception)
        {
            // log ex
            return StatusCode(500, new { code = "INTERNAL_SERVER_ERROR", error = "An unexpected error occurred." });
        }
    }

    [HttpGet("{hotelId:int}/availability")]
    public async Task<IActionResult> Availability(
        [FromRoute] int hotelId,
        [FromQuery] DateOnly from,
        [FromQuery] DateOnly to,
        [FromQuery] int guests,
        CancellationToken ct)
    {
        try
        {
            if (hotelId <= 0 || guests <= 0)
                return BadRequest(new { code = "VALIDATION_ERROR", error = "hotelId and guests must be positive." });

            if (from == default || to == default)
                return BadRequest(new { code = "VALIDATION_ERROR", error = "Both from and to are required." });

            if (to <= from)
                return BadRequest(new { code = "VALIDATION_ERROR", error = $"Check-out ({to:yyyy-MM-dd}) must be after check-in ({from:yyyy-MM-dd})." });

            var rooms = await _queries.FindAvailabilityAsync(hotelId, from, to, guests, ct);
            if (rooms.Count == 0)
            {
                return NotFound(new
                {
                    code = "NO_AVAILABILITY",
                    error = "No rooms available for the selected criteria."
                });
            }
            return Ok(rooms);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { code = "INVALID_ARGUMENT", error = ex.Message });
        }
        catch (TimeoutException ex)
        {
            return StatusCode(504, new { code = "TIMEOUT", error = ex.Message });
        }
        catch (OperationCanceledException)
        {
            return BadRequest(new { code = "REQUEST_CANCELLED", error = "The request was cancelled." });
        }
        catch (Exception)
        {
            // log ex
            return StatusCode(500, new { code = "INTERNAL_SERVER_ERROR", error = "An unexpected error occurred." });
        }
    }
}
