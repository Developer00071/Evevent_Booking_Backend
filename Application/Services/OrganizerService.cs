using Application.Abstractions.Persistence;
using Application.Abstractions.Security;
using Application.Common;
using Application.DTOs;
using Application.Exceptions;
using Application.Interfaces;
using Application.Mappings;
using Domain.Entities;

namespace Application.Services;

public class OrganizerService(
    IOrganizerRepository organizerRepository,
    IEventRepository eventRepository,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser) : IOrganizerService
{
    public async Task<OrganizerDto> CreateAsync(CreateOrganizerDto dto, CancellationToken cancellationToken = default)
    {
        var email = dto.ContactEmail.Trim().ToLowerInvariant();
        if (await organizerRepository.EmailExistsAsync(email, cancellationToken))
        {
            throw new ConflictException("An organizer with this contact email already exists.");
        }

        var organizer = new Organizer
        {
            CompanyName = dto.CompanyName.Trim(),
            ContactEmail = email,
            Phone = string.IsNullOrWhiteSpace(dto.Phone) ? null : dto.Phone.Trim()
        };
        organizerRepository.Add(organizer);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return organizer.ToDto();
    }

    public Task<PagedResponse<OrganizerDto>> GetPagedAsync(PageRequest pageRequest, CancellationToken cancellationToken = default) =>
        organizerRepository.GetPagedAsync(pageRequest, cancellationToken);

    public async Task<PagedResponse<EventDto>> GetEventsAsync(int organizerId, PageRequest pageRequest, CancellationToken cancellationToken = default)
    {
        if (!await organizerRepository.ExistsAsync(organizerId, cancellationToken))
        {
            throw NotFoundException.For("Organizer");
        }

        // Other users see only published events; the organizer and admins also see drafts and cancelled ones.
        var publishedOnly = !currentUser.CanManageEvent(organizerId);
        return await eventRepository.GetByOrganizerPagedAsync(organizerId, publishedOnly, pageRequest, cancellationToken);
    }
}
