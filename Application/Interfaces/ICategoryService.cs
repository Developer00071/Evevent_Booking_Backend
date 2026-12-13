using Application.Common;
using Application.DTOs;

namespace Application.Interfaces;

public interface ICategoryService
{
    Task<PagedResponse<CategoryDto>> GetCategories(PageRequest pageRequest);
}
