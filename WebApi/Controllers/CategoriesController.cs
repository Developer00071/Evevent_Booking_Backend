using Application.Common;
using Application.DTOs;
using Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace WebApi.Controllers;

[ApiController]
[Route("categories")]
public class CategoriesController(ICategoryService categoryService) : ControllerBase
{
    [HttpGet]
    public async Task<IResult> GetCategories([FromQuery] PageRequest pageRequest)
    {
        return Results.Ok(await categoryService.GetCategories(pageRequest));
    }
}
