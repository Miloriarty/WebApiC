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
public class OrderController : ControllerBase
{
    private readonly IOrderService _orderService;
    private readonly IAuthorizationService _authorization;

    public OrderController(
        IOrderService orderService,
        IAuthorizationService authorization)
    {
        _orderService = orderService;
        _authorization = authorization;
    }

    [HttpGet]
    [Authorize(Policy = Policies.AdminOnly)]
    public async Task<IActionResult> GetAll(
        int page = 1, int pageSize = 10, CancellationToken cancellationToken = default)
    {
        var (items, total) = await _orderService.GetAllAsync(page, pageSize, cancellationToken);

        Response.Headers["X-Total-Count"] = total.ToString();
        return Ok(items);
    }

    [HttpGet("my")]
    public async Task<IActionResult> GetMy(
        int page = 1, int pageSize = 10, CancellationToken cancellationToken = default)
    {
        if (User.GetUserId() is not { } userId) return Unauthorized();

        var (items, total) = await _orderService.GetForUserAsync(userId, page, pageSize, cancellationToken);

        Response.Headers["X-Total-Count"] = total.ToString();
        return Ok(items);
    }

    [HttpPost("checkout")]
    public async Task<IActionResult> Checkout(CancellationToken cancellationToken)
    {
        if (User.GetUserId() is not { } userId) return Unauthorized();

        try
        {
            var order = await _orderService.CheckoutAsync(userId, cancellationToken);
            return CreatedAtAction(nameof(GetById), new { id = order.Id }, order);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(int id, CancellationToken cancellationToken)
    {
        var order = await _orderService.GetByIdAsync(id, cancellationToken);
        if (order is null) return NotFound();
        if (!await _authorization.IsOwnerOrAdminAsync(User, order)) return Forbid();
        return Ok(order);
    }

    
    [HttpPost]
    public async Task<IActionResult> Create(CreateOrderDto dto, CancellationToken cancellationToken)
    {
        if (!await _authorization.IsOwnerOrAdminAsync(User, new OwnedBy(dto.IdUser))) return Forbid();

        try
        {
            var order = await _orderService.CreateAsync(dto, cancellationToken);
            return CreatedAtAction(nameof(GetById), new { id = order.Id }, order);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    
    [HttpPut("{id}")]
    [Authorize(Policy = Policies.AdminOnly)]
    public async Task<IActionResult> Update(int id, UpdateOrderDto dto, CancellationToken cancellationToken)
    {
        try
        {
            var order = await _orderService.UpdateAsync(id, dto, cancellationToken);
            if (order is null) return NotFound();
            return Ok(order);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpPatch("{id}")]
    [Authorize(Policy = Policies.AdminOnly)]
    public async Task<IActionResult> Patch(int id, PatchOrderDto dto, CancellationToken cancellationToken)
    {
        try
        {
            var order = await _orderService.PatchAsync(id, dto, cancellationToken);
            if (order is null) return NotFound();
            return Ok(order);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpDelete("{id}")]
    [Authorize(Policy = Policies.AdminOnly)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var deleted = await _orderService.DeleteAsync(id, cancellationToken);
        if (!deleted) return NotFound();
        return NoContent();
    }
}
