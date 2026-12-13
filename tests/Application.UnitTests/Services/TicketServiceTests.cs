using Application.Abstractions.Media;
using Application.Abstractions.Persistence;
using Application.Abstractions.Security;
using Application.Exceptions;
using Application.Services;
using Application.UnitTests.Fakes;
using Domain.Entities;
using Domain.Enums;
using NSubstitute;

namespace Application.UnitTests.Services;

public class TicketServiceTests
{
    private static readonly Guid Code = Guid.NewGuid();

    private readonly ITicketRepository tickets = Substitute.For<ITicketRepository>();
    private readonly UnitOfWorkFake unitOfWork = new();
    private readonly FakeTimeProvider clock = new();
    private readonly IQrCodeGenerator qr = Substitute.For<IQrCodeGenerator>();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private TicketService CreateService(ICurrentUser user) => new(tickets, unitOfWork, user, qr, clock);

    private Ticket GivenTicket(OrderStatus orderStatus = OrderStatus.Paid, double startsInHours = 1)
    {
        var start = clock.UtcNow.AddHours(startsInHours);
        var ticket = new Ticket
        {
            Code = Code, AttendeeId = 1, Price = 50,
            Order = new Order { Status = orderStatus },
            TicketType = new TicketType
            {
                Name = "GA",
                Event = new Event { Title = "Jazz", OrganizerId = 3, StartDate = start, EndDate = start.AddHours(3) }
            }
        };
        tickets.GetByCodeWithDetailsAsync(Code, Arg.Any<CancellationToken>()).Returns(ticket);
        return ticket;
    }

    [Fact]
    public async Task CheckIn_ByEventOrganizer_WithinWindow_MarksTicket()
    {
        var ticket = GivenTicket();

        await CreateService(FakeCurrentUser.Organizer(3)).CheckInAsync(Code, Ct);

        Assert.True(ticket.IsCheckedIn);
        Assert.Equal(clock.UtcNow, ticket.CheckedInAt);
    }

    [Fact]
    public async Task CheckIn_MoreThanTwoHoursBeforeStart_ThrowsConflict()
    {
        GivenTicket(startsInHours: 3);

        await Assert.ThrowsAsync<ConflictException>(() => CreateService(FakeCurrentUser.Organizer(3)).CheckInAsync(Code, Ct));
    }

    [Fact]
    public async Task CheckIn_OfUnpaidOrder_ThrowsConflict()
    {
        GivenTicket(orderStatus: OrderStatus.Pending);

        await Assert.ThrowsAsync<ConflictException>(() => CreateService(FakeCurrentUser.Organizer(3)).CheckInAsync(Code, Ct));
    }

    [Fact]
    public async Task CheckIn_ByOrganizerOfAnotherEvent_ThrowsForbidden()
    {
        GivenTicket();

        await Assert.ThrowsAsync<ForbiddenException>(() => CreateService(FakeCurrentUser.Organizer(99)).CheckInAsync(Code, Ct));
    }

    [Fact]
    public async Task Get_IsAllowedForOwner_ButNotForOtherAttendees()
    {
        GivenTicket();

        var ticket = await CreateService(FakeCurrentUser.Attendee(1)).GetAsync(Code, Ct);
        Assert.Equal(Code, ticket.Code);
        await Assert.ThrowsAsync<ForbiddenException>(() => CreateService(FakeCurrentUser.Attendee(2)).GetAsync(Code, Ct));
    }

    [Fact]
    public async Task QrCode_EncodesTheTicketCode_ForOwnerAndEventOrganizer()
    {
        GivenTicket();
        qr.GeneratePng(Code.ToString(), Arg.Any<int>()).Returns([0x89, 0x50, 0x4E, 0x47]);

        var forOwner = await CreateService(FakeCurrentUser.Attendee(1)).GetQrCodeAsync(Code, Ct);
        var forOrganizer = await CreateService(FakeCurrentUser.Organizer(3)).GetQrCodeAsync(Code, Ct);

        Assert.Equal(0x89, forOwner[0]);
        Assert.Equal(forOwner, forOrganizer);
    }

    [Fact]
    public async Task QrCode_IsForbiddenForOtherUsers()
    {
        GivenTicket();

        await Assert.ThrowsAsync<ForbiddenException>(() => CreateService(FakeCurrentUser.Attendee(2)).GetQrCodeAsync(Code, Ct));
        await Assert.ThrowsAsync<ForbiddenException>(() => CreateService(FakeCurrentUser.Organizer(99)).GetQrCodeAsync(Code, Ct));
        qr.DidNotReceiveWithAnyArgs().GeneratePng(default!, default);
    }
}
