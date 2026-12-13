using Application.Abstractions.Persistence;
using Application.Abstractions.Security;
using Application.Common;
using Application.DTOs;
using Application.Exceptions;
using Application.Interfaces;
using Application.Mappings;
using Domain.Entities;

namespace Application.Services;

public class AttendeeService(
    IAttendeeRepository attendeeRepository,
    IOrderRepository orderRepository,
    ITicketRepository ticketRepository,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    TimeProvider timeProvider) : IAttendeeService
{
    public async Task<AttendeeDto> CreateAsync(CreateAttendeeDto dto, CancellationToken cancellationToken = default)
    {
        var email = dto.Email.Trim().ToLowerInvariant();
        if (await attendeeRepository.EmailExistsAsync(email, cancellationToken))
        {
            throw new ConflictException("Email is already registered.");
        }

        var attendee = new Attendee
        {
            FullName = dto.FullName.Trim(),
            Email = email,
            RegisteredAt = timeProvider.GetUtcNow().UtcDateTime
        };
        attendeeRepository.Add(attendee);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return attendee.ToDto();
    }

    public Task<PagedResponse<AttendeeDto>> GetPagedAsync(PageRequest pageRequest, CancellationToken cancellationToken = default) =>
        attendeeRepository.GetPagedAsync(pageRequest, cancellationToken);

    public async Task<AttendeeProfileDto> GetProfileAsync(int id, CancellationToken cancellationToken = default)
    {
        currentUser.EnsureIsAttendeeOrAdmin(id);
        var attendee = await attendeeRepository.GetWithProfileAsync(id, cancellationToken)
            ?? throw NotFoundException.For("Attendee");
        return new AttendeeProfileDto
        {
            AttendeeId = attendee.Id,
            FullName = attendee.FullName,
            Email = attendee.Email,
            DateOfBirth = attendee.Profile?.DateOfBirth,
            City = attendee.Profile?.City,
            Bio = attendee.Profile?.Bio
        };
    }

    public async Task UpdateProfileAsync(int id, UpdateAttendeeProfileDto dto, CancellationToken cancellationToken = default)
    {
        currentUser.EnsureIsAttendeeOrAdmin(id);
        var attendee = await attendeeRepository.GetWithProfileAsync(id, cancellationToken)
            ?? throw NotFoundException.For("Attendee");
        attendee.Profile ??= new AttendeeProfile { AttendeeId = id };
        attendee.Profile.DateOfBirth = dto.DateOfBirth;
        attendee.Profile.City = string.IsNullOrWhiteSpace(dto.City) ? null : dto.City.Trim();
        attendee.Profile.Bio = string.IsNullOrWhiteSpace(dto.Bio) ? null : dto.Bio.Trim();
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task<PagedResponse<OrderDto>> GetOrdersAsync(int id, PageRequest pageRequest, CancellationToken cancellationToken = default)
    {
        await EnsureExistsAsync(id, cancellationToken);
        return await orderRepository.GetByAttendeePagedAsync(id, pageRequest, cancellationToken);
    }

    public async Task<PagedResponse<TicketDto>> GetTicketsAsync(int id, PageRequest pageRequest, CancellationToken cancellationToken = default)
    {
        await EnsureExistsAsync(id, cancellationToken);
        return await ticketRepository.GetByAttendeePagedAsync(id, pageRequest, cancellationToken);
    }

    private async Task EnsureExistsAsync(int id, CancellationToken cancellationToken)
    {
        currentUser.EnsureIsAttendeeOrAdmin(id);
        if (!await attendeeRepository.ExistsAsync(id, cancellationToken))
        {
            throw NotFoundException.For("Attendee");
        }
    }
}
