using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebApi.Auth;
using WebApi.Dtos;
using WebApi.Services;

namespace WebApi.Controllers;

[ApiController]
[ApiVersionNeutral]
[Authorize]
[Route("api/[controller]")]
public class ReservationController : ControllerBase
{
    private readonly IReservationService _reservationService;
    private readonly IAuthorizationService _authorization;

    public ReservationController(IReservationService reservationService, IAuthorizationService authorization)
    {
        _reservationService = reservationService;
        _authorization = authorization;
    }

    [HttpGet]
    [Authorize(Policy = Policies.AdminOnly)]
    public async Task<IActionResult> GetAll(
        int page = 1, int pageSize = 10, CancellationToken cancellationToken = default)
    {
        var (items, total) = await _reservationService.GetAllAsync(page, pageSize, cancellationToken);

        Response.Headers["X-Total-Count"] = total.ToString();
        return Ok(items);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(int id, CancellationToken cancellationToken)
    {
        var reservation = await _reservationService.GetByIdAsync(id, cancellationToken);
        if (reservation is null) return NotFound();
        if (!await _authorization.IsOwnerOrAdminAsync(User, reservation)) return Forbid();
        return Ok(reservation);
    }

    [HttpPost]
    public async Task<IActionResult> Reserve(CreateReservationDto dto, CancellationToken cancellationToken)
    {
        if (!await _authorization.IsOwnerOrAdminAsync(User, new OwnedBy(dto.UserId))) return Forbid();

        try
        {
            var reservation = await _reservationService.ReserveAsync(dto, cancellationToken);
            return CreatedAtAction(nameof(GetById), new { id = reservation.Id }, reservation);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpPost("{id}/cancel")]
    public async Task<IActionResult> Cancel(int id, CancellationToken cancellationToken)
    {
        var existing = await _reservationService.GetByIdAsync(id, cancellationToken);
        if (existing is null)
            return NotFound(new { error = $"Active reservation with Id {id} was not found." });
        if (!await _authorization.IsOwnerOrAdminAsync(User, existing)) return Forbid();

        var reservation = await _reservationService.CancelAsync(id, cancellationToken);
        if (reservation is null)
            return NotFound(new { error = $"Active reservation with Id {id} was not found." });
        return Ok(reservation);
    }
}
