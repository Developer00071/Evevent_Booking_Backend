using Application.Abstractions.Persistence;
using Application.Common;
using Application.DTOs;
using Application.Exceptions;
using Application.Interfaces;
using Application.Mappings;
using Domain.Entities;

namespace Application.Services;

public class VenueService(IVenueRepository venueRepository, IUnitOfWork unitOfWork) : IVenueService
{
    public async Task<VenueDto> CreateAsync(CreateVenueDto dto, CancellationToken cancellationToken = default)
    {
        var venue = new Venue
        {
            Name = dto.Name.Trim(),
            Address = dto.Address.Trim(),
            City = dto.City.Trim(),
            Capacity = dto.Capacity
        };
        venueRepository.Add(venue);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return venue.ToDto();
    }

    public Task<PagedResponse<VenueDto>> GetPagedAsync(PageRequest pageRequest, CancellationToken cancellationToken = default) =>
        venueRepository.GetPagedAsync(pageRequest, cancellationToken);

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var venue = await venueRepository.GetByIdAsync(id, cancellationToken)
            ?? throw NotFoundException.For("Venue");
        if (await venueRepository.HasEventsAsync(id, cancellationToken))
        {
            throw new ConflictException("Venue has events and cannot be deleted.");
        }

        venueRepository.Remove(venue);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
