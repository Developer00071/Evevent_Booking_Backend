using Application.Common;
using Application.DTOs;
using Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace WebApi.Controllers;

/// <summary>Event categories (cached).</summary>
[ApiController]
[Route("api/categories")]
[Produces("application/json")]
public class CategoriesController(ICategoryService categoryService) : ControllerBase
{
    /// <summary>Returns categories ordered by name.</summary>
    [HttpGet]
    [ProducesResponseType<Response<PagedResponse<CategoryDto>>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [AllowAnonymous]
    public async Task<ActionResult<Response<PagedResponse<CategoryDto>>>> GetCategories(
        [FromQuery] PageRequest pageRequest, CancellationToken cancellationToken)
    {
        return Ok(Response<PagedResponse<CategoryDto>>.Ok(await categoryService.GetPagedAsync(pageRequest, cancellationToken)));
    }
}
