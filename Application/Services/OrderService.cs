using Application.Abstractions.Caching;
using Application.Abstractions.Email;
using Application.Abstractions.Persistence;
using Application.Abstractions.Security;
using Application.Common;
using Application.DTOs;
using Application.Exceptions;
using Application.Interfaces;
using Domain.Entities;
using Domain.Enums;

namespace Application.Services;

public class OrderService(
    IOrderRepository orderRepository,
    IAttendeeRepository attendeeRepository,
    ITicketTypeRepository ticketTypeRepository,
    ITicketRepository ticketRepository,
    IUnitOfWork unitOfWork,
    ICacheService cache,
    ICurrentUser currentUser,
    IEmailService emailService,
    TimeProvider timeProvider) : IOrderService
{
    private DateTime UtcNow => timeProvider.GetUtcNow().UtcDateTime;

    public async Task<OrderDto> CreateAsync(CreateOrderDto dto, CancellationToken cancellationToken = default)
    {
        var attendeeId = currentUser.RequireAttendeeId();
        var requested = dto.Items
            .GroupBy(item => item.TicketTypeId)
            .Select(group => new { TicketTypeId = group.Key, Quantity = group.Sum(item => item.Quantity) })
            .ToList();
        var orderId = 0;
        var eventId = 0;

        // SERIALIZABLE + retry: two buyers can never take the same last tickets.
        await unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            if (!await attendeeRepository.ExistsAsync(attendeeId, ct))
            {
                throw NotFoundException.For("Attendee");
            }

            var ticketTypes = await ticketTypeRepository.GetByIdsWithEventAsync(
                requested.Select(item => item.TicketTypeId).ToList(), ct);
            if (ticketTypes.Count != requested.Count)
            {
                throw new BadRequestException("One or more ticket types do not exist.");
            }
            if (ticketTypes.Select(ticketType => ticketType.EventId).Distinct().Count() > 1)
            {
                throw new ConflictException("An order can contain tickets for only one event.");
            }

            var eventEntity = ticketTypes[0].Event;
            if (eventEntity.Status != EventStatus.Published || eventEntity.StartDate <= UtcNow)
            {
                throw new ConflictException("Tickets can only be purchased for future published events.");
            }

            var alreadyOwned = await ticketRepository.CountActiveAsync(attendeeId, eventEntity.Id, ct);
            if (alreadyOwned + requested.Sum(item => item.Quantity) > BookingRules.MaxTicketsPerAttendeePerEvent)
            {
                throw new ConflictException(
                    $"An attendee can hold at most {BookingRules.MaxTicketsPerAttendeePerEvent} tickets per event.");
            }

            var now = UtcNow;
            var order = new Order { AttendeeId = attendeeId, CreatedAt = now, Status = OrderStatus.Pending };
            foreach (var item in requested)
            {
                var ticketType = ticketTypes.Single(type => type.Id == item.TicketTypeId);
                if (ticketType.Quantity - ticketType.SoldCount < item.Quantity)
                {
                    throw new ConflictException($"Not enough '{ticketType.Name}' tickets are available.");
                }

                ticketType.SoldCount += item.Quantity;
                order.TotalAmount += ticketType.Price * item.Quantity;
                for (var index = 0; index < item.Quantity; index++)
                {
                    order.Tickets.Add(new Ticket
                    {
                        TicketTypeId = ticketType.Id,
                        AttendeeId = attendeeId,
                        Code = Guid.NewGuid(),
                        Price = ticketType.Price,
                        PurchasedAt = now
                    });
                }
            }

            orderRepository.Add(order);
            await unitOfWork.SaveChangesAsync(ct);
            orderId = order.Id;
            eventId = eventEntity.Id;
        }, cancellationToken);

        await cache.RemoveByTagAsync(CacheKeys.EventTag(eventId), cancellationToken);
        return await GetAsync(orderId, cancellationToken);
    }

    public async Task<OrderDto> GetAsync(int id, CancellationToken cancellationToken = default)
    {
        var order = await orderRepository.GetDtoAsync(id, cancellationToken) ?? throw NotFoundException.For("Order");
        currentUser.EnsureIsAttendeeOrAdmin(order.AttendeeId);
        return order;
    }

    public async Task PayAsync(int id, CancellationToken cancellationToken = default)
    {
        var order = await orderRepository.GetByIdAsync(id, cancellationToken)
            ?? throw NotFoundException.For("Order");
        if (order.AttendeeId != currentUser.AttendeeId)
        {
            throw new ForbiddenException("Only the buyer can pay for the order.");
        }
        if (order.Status != OrderStatus.Pending || order.CreatedAt <= UtcNow - BookingRules.ReservationTime)
        {
            throw new ConflictException("Only unexpired pending orders can be paid.");
        }

        // The xmin concurrency token makes this fail with 409 if the expiration job changed the order meanwhile.
        order.Status = OrderStatus.Paid;
        order.PaidAt = UtcNow;
        await unitOfWork.SaveChangesAsync(cancellationToken);

        // Queued and sent in the background: a mail server problem does not affect the payment.
        var attendee = await attendeeRepository.GetByIdAsync(order.AttendeeId, cancellationToken);
        var paidOrder = await orderRepository.GetDtoAsync(id, cancellationToken);
        if (attendee is not null && paidOrder is not null)
        {
            await emailService.SendOrderConfirmationAsync(attendee.Email, attendee.FullName, paidOrder, cancellationToken);
        }
    }

    public async Task CancelAsync(int id, CancellationToken cancellationToken = default)
    {
        var eventIds = new List<int>();
        await unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var order = await orderRepository.GetWithTicketsAsync(id, ct)
                ?? throw NotFoundException.For("Order");
            currentUser.EnsureIsAttendeeOrAdmin(order.AttendeeId);
            if (order.Status != OrderStatus.Pending)
            {
                throw new ConflictException("Only pending orders can be cancelled.");
            }

            order.Status = OrderStatus.Cancelled;
            ReleaseTickets(order);
            await unitOfWork.SaveChangesAsync(ct);
            eventIds = order.Tickets.Select(ticket => ticket.TicketType.EventId).Distinct().ToList();
        }, cancellationToken);
        await InvalidateEventsAsync(eventIds, cancellationToken);
    }

    public async Task<int> ExpireOverdueAsync(CancellationToken cancellationToken = default)
    {
        var expiredCount = 0;
        var eventIds = new List<int>();
        await unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var orders = await orderRepository.GetPendingCreatedBeforeAsync(UtcNow - BookingRules.ReservationTime, ct);
            foreach (var order in orders)
            {
                order.Status = OrderStatus.Expired;
                ReleaseTickets(order);
            }

            await unitOfWork.SaveChangesAsync(ct);
            expiredCount = orders.Count;
            eventIds = orders.SelectMany(order => order.Tickets).Select(ticket => ticket.TicketType.EventId).Distinct().ToList();
        }, cancellationToken);
        await InvalidateEventsAsync(eventIds, cancellationToken);
        return expiredCount;
    }

    private static void ReleaseTickets(Order order)
    {
        foreach (var ticket in order.Tickets)
        {
            ticket.TicketType.SoldCount--;
        }
    }

    private async Task InvalidateEventsAsync(IEnumerable<int> eventIds, CancellationToken cancellationToken)
    {
        foreach (var eventId in eventIds)
        {
            await cache.RemoveByTagAsync(CacheKeys.EventTag(eventId), cancellationToken);
        }
    }
}
