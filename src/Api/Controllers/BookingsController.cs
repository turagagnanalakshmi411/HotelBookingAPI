using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Waracle.HotelBooking.Application;

namespace Waracle.HotelBooking.Api.Controllers;

public record CreateBookingRequest(int HotelId, int RoomId, DateOnly CheckIn, DateOnly CheckOut, int Guests);

public sealed class CreateBookingRequestValidator : AbstractValidator<CreateBookingRequest>
{
    public CreateBookingRequestValidator()
    {
        RuleFor(x => x.HotelId).GreaterThan(0);
        RuleFor(x => x.RoomId).GreaterThan(0);
        RuleFor(x => x.Guests).GreaterThan(0);


        RuleFor(x => x.CheckIn)
            .NotEmpty().WithName("check-in date")
            .GreaterThanOrEqualTo(DateOnly.FromDateTime(DateTime.UtcNow.Date))
            .WithMessage("Check-in date cannot be in the past.");

        RuleFor(x => x.CheckOut)
            .NotEmpty().WithName("check-out date")
            .GreaterThan(x => x.CheckIn)
            .WithMessage(x => $"Check-out ({x.CheckOut:yyyy-MM-dd}) must be after check-in ({x.CheckIn:yyyy-MM-dd}).");
    }
}

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/bookings")]
public class BookingsController : ControllerBase
{
    private readonly IBookingService _bookings;
    private readonly IValidator<CreateBookingRequest> _validator;

    public BookingsController(IBookingService bookings, IValidator<CreateBookingRequest> validator)
    {
        _bookings = bookings;
        _validator = validator;
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateBookingRequest req, CancellationToken ct)
    {
        try
        {
            var vr = await _validator.ValidateAsync(req, ct);
            if (!vr.IsValid)
            {
                return BadRequest(new
                {
                    code = "VALIDATION_ERROR",
                    errors = vr.Errors.Select(e => e.ErrorMessage)
                });
            }

            var (ok, error, reference) =
                await _bookings.CreateAsync(req.HotelId, req.RoomId, req.CheckIn, req.CheckOut, req.Guests, ct);

            return ok
                ? Ok(new { reference })
                : BadRequest(new { code = "BOOKING_FAILED", error });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { code = "INVALID_ARGUMENT", error = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { code = "CONFLICT", error = ex.Message });
        }
        catch (TimeoutException ex)
        {
            return StatusCode(504, new { code = "TIMEOUT", error = ex.Message });
        }
        catch (Exception ex)
        {
            // Log the exception here with ILogger (not shown for brevity)
            return StatusCode(500, new { code = "INTERNAL_SERVER_ERROR", error = "An unexpected error occurred." });
        }
    }

    [HttpGet("{reference}")]
    public async Task<IActionResult> GetByReference([FromRoute] string reference, CancellationToken ct)
    {
        try
        {
            var dto = await _bookings.GetByReferenceAsync(reference, ct);
            return dto is null
                ? NotFound(new { code = "NOT_FOUND", error = $"Booking '{reference}' not found." })
                : Ok(dto);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { code = "INVALID_ARGUMENT", error = ex.Message });
        }
        catch (Exception ex)
        {
            // Log the exception
            return StatusCode(500, new { code = "INTERNAL_SERVER_ERROR", error = "An unexpected error occurred." });
        }
    }
}
