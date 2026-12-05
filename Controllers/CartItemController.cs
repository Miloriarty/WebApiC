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
public class CartItemController : ControllerBase
{
    private readonly ICrudService<CartItemDto, CreateCartItemDto, UpdateCartItemDto, PatchCartItemDto> _cartItemService;
    private readonly IReadService<CartDto> _cartService;
    private readonly IAuthorizationService _authorization;

    public CartItemController(
        ICrudService<CartItemDto, CreateCartItemDto, UpdateCartItemDto, PatchCartItemDto> cartItemService,
        IReadService<CartDto> cartService,
        IAuthorizationService authorization)
    {
        _cartItemService = cartItemService;
        _cartService = cartService;
        _authorization = authorization;
    }

    [HttpGet]
    [Authorize(Policy = Policies.AdminOnly)]
    public async Task<IActionResult> GetAll(
        int page = 1, int pageSize = 10, CancellationToken cancellationToken = default)
    {
        var (items, total) = await _cartItemService.GetAllAsync(page, pageSize, cancellationToken);

        Response.Headers["X-Total-Count"] = total.ToString();
        return Ok(items);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(int id, CancellationToken cancellationToken)
    {
        var cartItem = await _cartItemService.GetByIdAsync(id, cancellationToken);
        if (cartItem is null) return NotFound();
        if (!await CanAccessCartAsync(cartItem.CartId, cancellationToken)) return Forbid();
        return Ok(cartItem);
    }

    [HttpPost]
    public async Task<IActionResult> Create(CreateCartItemDto dto, CancellationToken cancellationToken)
    {
        if (!await CanAccessCartAsync(dto.CartId, cancellationToken)) return Forbid();

        try
        {
            var cartItem = await _cartItemService.CreateAsync(dto, cancellationToken);
            return CreatedAtAction(nameof(GetById), new { id = cartItem.Id }, cartItem);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, UpdateCartItemDto dto, CancellationToken cancellationToken)
    {
        var existing = await _cartItemService.GetByIdAsync(id, cancellationToken);
        if (existing is null) return NotFound();
        
        if (!await CanAccessCartAsync(existing.CartId, cancellationToken) ||
            !await CanAccessCartAsync(dto.CartId, cancellationToken)) return Forbid();

        try
        {
            var cartItem = await _cartItemService.UpdateAsync(id, dto, cancellationToken);
            if (cartItem is null) return NotFound();
            return Ok(cartItem);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpPatch("{id}")]
    public async Task<IActionResult> Patch(int id, PatchCartItemDto dto, CancellationToken cancellationToken)
    {
        var existing = await _cartItemService.GetByIdAsync(id, cancellationToken);
        if (existing is null) return NotFound();
        if (!await CanAccessCartAsync(existing.CartId, cancellationToken) ||
            !await CanAccessCartAsync(dto.CartId ?? existing.CartId, cancellationToken)) return Forbid();

        try
        {
            var cartItem = await _cartItemService.PatchAsync(id, dto, cancellationToken);
            if (cartItem is null) return NotFound();
            return Ok(cartItem);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var existing = await _cartItemService.GetByIdAsync(id, cancellationToken);
        if (existing is null) return NotFound();
        if (!await CanAccessCartAsync(existing.CartId, cancellationToken)) return Forbid();

        var deleted = await _cartItemService.DeleteAsync(id, cancellationToken);
        if (!deleted) return NotFound();
        return NoContent();
    }

    private async Task<bool> CanAccessCartAsync(int cartId, CancellationToken cancellationToken)
    {
        var cart = await _cartService.GetByIdAsync(cartId, cancellationToken);
        
        return cart is null || await _authorization.IsOwnerOrAdminAsync(User, cart);
    }
}
