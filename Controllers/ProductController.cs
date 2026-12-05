using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebApi.Auth;
using WebApi.Dtos;
using WebApi.Infrastructure;
using WebApi.Mapping;
using WebApi.Services;

namespace WebApi.Controllers;

[ApiController]
[ApiVersion(ApiVersions.V1)]
[ApiVersion(ApiVersions.V2)]
[Route("api/[controller]")]
public class ProductController : ControllerBase
{
    private readonly IProductService _productService;

    public ProductController(IProductService productService)
    {
        _productService = productService;
    }

    [HttpGet]
    [MapToApiVersion(ApiVersions.V1)]
    [ProducesResponseType(typeof(List<ProductDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(
        int page = 1, int pageSize = 10, int? categoryId = null, string? search = null,
        CancellationToken cancellationToken = default)
    {
        var (items, total) = await _productService.SearchAsync(categoryId, search, page, pageSize, cancellationToken);

        Response.Headers["X-Total-Count"] = total.ToString();
        return Ok(items);
    }

    [HttpGet]
    [MapToApiVersion(ApiVersions.V2)]
    [ProducesResponseType(typeof(ProductPageV2Dto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAllV2(
        int page = 1, int pageSize = 10, int? categoryId = null, string? search = null,
        CancellationToken cancellationToken = default)
    {
        (page, pageSize) = Paging.Normalize(page, pageSize);
        var (items, total) = await _productService.SearchAsync(categoryId, search, page, pageSize, cancellationToken);

        return Ok(items.ToV2Page(page, pageSize, total));
    }

    [HttpGet("{id}")]
    [MapToApiVersion(ApiVersions.V1)]
    [ProducesResponseType(typeof(ProductDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(int id, CancellationToken cancellationToken)
    {
        var product = await _productService.GetByIdAsync(id, cancellationToken);
        if (product is null) return NotFound();
        return Ok(product);
    }

    [HttpGet("{id}")]
    [MapToApiVersion(ApiVersions.V2)]
    [ProducesResponseType(typeof(ProductV2Dto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetByIdV2(int id, CancellationToken cancellationToken)
    {
        var product = await _productService.GetByIdAsync(id, cancellationToken);
        if (product is null) return NotFound();
        return Ok(product.ToV2());
    }

    [Authorize(Policy = Policies.AdminOnly)]
    [HttpPost]
    [MapToApiVersion(ApiVersions.V1)]
    [MapToApiVersion(ApiVersions.V2)]
    public async Task<IActionResult> Create(CreateProductDto dto, CancellationToken cancellationToken)
    {
        try
        {
            var product = await _productService.CreateAsync(dto, cancellationToken);
            var version = HttpContext.GetRequestedApiVersion();
            var getAction = version?.MajorVersion == 2 ? nameof(GetByIdV2) : nameof(GetById);
            var routeValues = new RouteValueDictionary
            {
                ["id"] = product.Id,
                ["api-version"] = version?.ToString()
            };
            return CreatedAtAction(getAction, routeValues, product);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [Authorize(Policy = Policies.AdminOnly)]
    [HttpPut("{id}")]
    [MapToApiVersion(ApiVersions.V1)]
    public async Task<IActionResult> Update(int id, UpdateProductDto dto, CancellationToken cancellationToken)
    {
        try
        {
            var product = await _productService.UpdateAsync(id, dto, cancellationToken);
            if (product is null) return NotFound();
            return Ok(product);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [Authorize(Policy = Policies.AdminOnly)]
    [HttpPatch("{id}")]
    [MapToApiVersion(ApiVersions.V1)]
    [MapToApiVersion(ApiVersions.V2)]
    public async Task<IActionResult> Patch(int id, PatchProductDto dto, CancellationToken cancellationToken)
    {
        try
        {
            var product = await _productService.PatchAsync(id, dto, cancellationToken);
            if (product is null) return NotFound();
            return Ok(product);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [Authorize(Policy = Policies.AdminOnly)]
    [HttpDelete("{id}")]
    [MapToApiVersion(ApiVersions.V1)]
    [MapToApiVersion(ApiVersions.V2)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var deleted = await _productService.DeleteAsync(id, cancellationToken);
        if (!deleted) return NotFound();
        return NoContent();
    }
}
