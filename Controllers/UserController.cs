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
public class UserController : ControllerBase
{
    private readonly ICrudService<UserDto, CreateUserDto, UpdateUserDto, PatchUserDto> _userService;
    private readonly IAuthorizationService _authorization;

    public UserController(
        ICrudService<UserDto, CreateUserDto, UpdateUserDto, PatchUserDto> userService,
        IAuthorizationService authorization)
    {
        _userService = userService;
        _authorization = authorization;
    }

    [HttpGet]
    [Authorize(Policy = Policies.AdminOnly)]
    public async Task<IActionResult> GetAll(
        int page = 1, int pageSize = 10, CancellationToken cancellationToken = default)
    {
        var (items, total) = await _userService.GetAllAsync(page, pageSize, cancellationToken);

        Response.Headers["X-Total-Count"] = total.ToString();
        return Ok(items);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(int id, CancellationToken cancellationToken)
    {
        var user = await _userService.GetByIdAsync(id, cancellationToken);
        if (user is null) return NotFound();
        if (!await _authorization.IsOwnerOrAdminAsync(User, user)) return Forbid();
        return Ok(user);
    }

    [HttpPost]
    [Authorize(Policy = Policies.AdminOnly)]
    public async Task<IActionResult> Create(CreateUserDto dto, CancellationToken cancellationToken)
    {
        try
        {
            var user = await _userService.CreateAsync(dto, cancellationToken);
            return CreatedAtAction(nameof(GetById), new { id = user.Id }, user);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, UpdateUserDto dto, CancellationToken cancellationToken)
    {
        var existing = await _userService.GetByIdAsync(id, cancellationToken);
        if (existing is null) return NotFound();
        if (!await _authorization.IsOwnerOrAdminAsync(User, existing)) return Forbid();
        if (ChangesPrivileges(existing, dto.RoleId, dto.IsActive)) return PrivilegesForbidden();

        try
        {
            var user = await _userService.UpdateAsync(id, dto, cancellationToken);
            if (user is null) return NotFound();
            return Ok(user);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpPatch("{id}")]
    public async Task<IActionResult> Patch(int id, PatchUserDto dto, CancellationToken cancellationToken)
    {
        var existing = await _userService.GetByIdAsync(id, cancellationToken);
        if (existing is null) return NotFound();
        if (!await _authorization.IsOwnerOrAdminAsync(User, existing)) return Forbid();
        if (ChangesPrivileges(existing, dto.RoleId, dto.IsActive)) return PrivilegesForbidden();

        try
        {
            var user = await _userService.PatchAsync(id, dto, cancellationToken);
            if (user is null) return NotFound();
            return Ok(user);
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
        var deleted = await _userService.DeleteAsync(id, cancellationToken);
        if (!deleted) return NotFound();
        return NoContent();
    }

    private bool ChangesPrivileges(UserDto existing, int? roleId, bool? isActive) =>
        !User.IsInRole(Roles.Admin) &&
        ((roleId is { } r && r != existing.Role.Id) || (isActive is { } a && a != existing.IsActive));

    private ObjectResult PrivilegesForbidden() => StatusCode(StatusCodes.Status403Forbidden,
        new { error = "Only an administrator can change an account's role or active status." });
}
