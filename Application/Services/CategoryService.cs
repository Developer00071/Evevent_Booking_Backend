using Application.Common;
using System.Net;
using Application;
using Application.DTOs;
using Application.Interfaces;
using Domain.Entities;
using Domain.Enums;
using Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Application.Services;

public class CategoryService(ICategoryRepository categoryRepository) : ICategoryService
{
    public async Task<PagedResponse<CategoryDto>> GetCategories(PageRequest pageRequest)
    {
        return await categoryRepository.GetQuery().AsNoTracking()
            .OrderBy(category => category.Name)
            .ThenBy(category => category.Id)
            .Select(category => new CategoryDto { Id = category.Id, Name = category.Name })
            .ToPagedResponseAsync(pageRequest);
    }
}
