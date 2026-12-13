using Application.Common;
using Application.DTOs;

namespace Application.Interfaces;

public interface ICategoryService
{
    Task<PagedResponse<CategoryDto>> GetPagedAsync(PageRequest pageRequest, CancellationToken cancellationToken = default);
}
