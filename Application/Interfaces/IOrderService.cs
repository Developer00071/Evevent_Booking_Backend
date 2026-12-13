using Application.Common;
using Application.DTOs;

namespace Application.Interfaces;

public interface IOrderService
{
    Task<OrderDto> CreateAsync(CreateOrderDto dto, CancellationToken cancellationToken = default);
    Task<OrderDto> GetAsync(int id, CancellationToken cancellationToken = default);
    Task PayAsync(int id, CancellationToken cancellationToken = default);
    Task CancelAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>Expires unpaid orders older than the reservation time and releases their tickets.</summary>
    Task<int> ExpireOverdueAsync(CancellationToken cancellationToken = default);
}
