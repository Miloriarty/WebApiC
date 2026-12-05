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
public class CartController : ControllerBase
{
    private readonly ICartService _cartService;
    private readonly IAuthorizationService _authorization;

    public CartController(
        ICartService cartService,
        IAuthorizationService authorization)
    {
        _cartService = cartService;
        _authorization = authorization;
    }

    [HttpGet]
    [Authorize(Policy = Policies.AdminOnly)]
    public async Task<IActionResult> GetAll(
        int page = 1, int pageSize = 10, CancellationToken cancellationToken = default)
    {
        var (items, total) = await _cartService.GetAllAsync(page, pageSize, cancellationToken);

        Response.Headers["X-Total-Count"] = total.ToString();
        return Ok(items);
    }

    [HttpGet("my")]
    public async Task<IActionResult> GetMy(CancellationToken cancellationToken)
    {
        if (User.GetUserId() is not { } userId) return Unauthorized();
        return Ok(await _cartService.GetOrCreateForUserAsync(userId, cancellationToken));
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(int id, CancellationToken cancellationToken)
    {
        var cart = await _cartService.GetByIdAsync(id, cancellationToken);
        if (cart is null) return NotFound();
        if (!await _authorization.IsOwnerOrAdminAsync(User, cart)) return Forbid();
        return Ok(cart);
    }

    [HttpPost]
    public async Task<IActionResult> Create(CreateCartDto dto, CancellationToken cancellationToken)
    {
        if (!await _authorization.IsOwnerOrAdminAsync(User, new OwnedBy(dto.IdUser))) return Forbid();

        try
        {
            var cart = await _cartService.CreateAsync(dto, cancellationToken);
            return CreatedAtAction(nameof(GetById), new { id = cart.Id }, cart);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpPut("{id}")]
    [Authorize(Policy = Policies.AdminOnly)]
    public async Task<IActionResult> Update(int id, UpdateCartDto dto, CancellationToken cancellationToken)
    {
        try
        {
            var cart = await _cartService.UpdateAsync(id, dto, cancellationToken);
            if (cart is null) return NotFound();
            return Ok(cart);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpPatch("{id}")]
    [Authorize(Policy = Policies.AdminOnly)]
    public async Task<IActionResult> Patch(int id, PatchCartDto dto, CancellationToken cancellationToken)
    {
        try
        {
            var cart = await _cartService.PatchAsync(id, dto, cancellationToken);
            if (cart is null) return NotFound();
            return Ok(cart);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var cart = await _cartService.GetByIdAsync(id, cancellationToken);
        if (cart is null) return NotFound();
        if (!await _authorization.IsOwnerOrAdminAsync(User, cart)) return Forbid();

        var deleted = await _cartService.DeleteAsync(id, cancellationToken);
        if (!deleted) return NotFound();
        return NoContent();
    }
}
