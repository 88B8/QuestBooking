using QuestBooking.Constants.Database;
using QuestBooking.Context.Contracts;
using QuestBooking.Entities.Bookings;
using QuestBooking.Entities.Contracts;
using QuestBooking.Entities.Identity;
using QuestBooking.Repositories.Contracts.Models;
using QuestBooking.Repositories.Contracts.ReadRepositories;
using QuestBooking.Repositories.Contracts.WriteRepositories;
using QuestBooking.Services.Contracts.Exceptions;
using QuestBooking.Services.Contracts.Models.Bookings;
using QuestBooking.Services.Contracts.Models.Common;
using QuestBooking.Services.Contracts.Services;
using QuestBooking.Services.Infrastructure;

namespace QuestBooking.Services.Services;

internal sealed class BookingService(
    IBookingReadRepository read, IBookingWriteRepository write, IUserWriteRepository users,
    IUnitOfWork work, CursorCodec cursors) : IBookingService
{
    public async Task<Page<BookingModel>> ListAsync(Caller caller, string? status, Guid? sessionId,
        PageRequest page, CancellationToken ct)
    {
        var parsedStatus = status switch
        {
            null => (BookingStatus?)null,
            "pending" => BookingStatus.Pending,
            "confirmed" => BookingStatus.Confirmed,
            "cancelled" => BookingStatus.Cancelled,
            "completed" => BookingStatus.Completed,
            _ => throw Validation.Invalid()
        };
        if (sessionId == Guid.Empty)
            throw Validation.Invalid();
        var scope = CursorCodec.Scope("bookings", caller.Id, caller.IsAdmin, status, sessionId);
        var after = cursors.Read(page, scope, true);
        var filter = new BookingFilter(Owner(caller), parsedStatus, sessionId);
        var rows = await read.ListAsync(filter, after, page.Limit + 1, ct);
        return cursors.Page(rows, page.Limit, scope, Map, row => new SeekKey(row.Id, row.CreatedAt));
    }

    public async Task<BookingModel> GetAsync(Caller caller, Guid id, CancellationToken ct)
    {
        Validation.Id(id);
        var booking = await read.FindAsync(id, Owner(caller), ct) ?? throw new ScenarioException("not_found");
        return Map(booking);
    }

    public async Task<BookingResult> CreateAsync(Caller caller, CreateBookingModel input, CancellationToken ct)
    {
        if (caller.IsAdmin)
            throw new ScenarioException("forbidden");
        Validation.Id(input.Id);
        Validation.Id(input.SessionId);
        if (input.PlayerCount <= 0)
            throw Validation.Invalid();

        try
        {
            var (booking, created) = await work.CommitAsync(async (now, token) =>
            {
                await EnsureActiveAsync(caller, token);
                var existing = await write.FindForCreateAsync(input.Id, token);
                if (existing is not null)
                    return (Match(existing, caller.Id, input), false);

                var session = await write.FindSessionAsync(input.SessionId, token);
                if (session is null || session.Quest.DeletedAt is not null ||
                    session.Quest.Location.DeletedAt is not null || session.Quest.Difficulty.DeletedAt is not null)
                    throw new ScenarioException("not_found");
                if (!session.IsOpen || !session.Quest.IsActive || session.StartsAt <= now)
                    throw new ScenarioException("session_not_available");
                if (input.PlayerCount < session.Quest.MinPlayers || input.PlayerCount > session.Quest.MaxPlayers)
                    throw new ScenarioException("invalid_player_count");

                var newBooking = new Booking
                {
                    Id = input.Id, SessionId = session.Id, UserId = caller.Id, PlayerCount = input.PlayerCount,
                    TotalPrice = session.PriceKopecks, Status = BookingStatus.Confirmed
                };
                write.Add(newBooking);
                return (newBooking, true);
            }, AuditActor.Client(caller.Id), ct);
            return new BookingResult(Map(booking), created);
        }
        catch (StorageConflictException error) when (error.Kind == StorageConflict.Unique &&
            error.Constraint is "bookings_pkey" or Persistence.BookingsUniqueSession)
        {
            var existing = await write.FindForCreateAsync(input.Id, ct);
            if (existing is not null)
                return new BookingResult(Map(Match(existing, caller.Id, input)), false);
            throw new ScenarioException(error.Constraint == Persistence.BookingsUniqueSession
                ? "session_already_booked" : "booking_id_conflict");
        }
    }

    public Task<BookingModel> CancelAsync(Caller caller, Guid id, CancellationToken ct) =>
        TransitionAsync(caller, id, BookingStatus.Cancelled, ct);

    public Task<BookingModel> CompleteAsync(Caller caller, Guid id, CancellationToken ct) =>
        TransitionAsync(caller, id, BookingStatus.Completed, ct);

    private async Task<BookingModel> TransitionAsync(Caller caller, Guid id, BookingStatus target,
        CancellationToken ct)
    {
        Validation.Id(id);
        if (target == BookingStatus.Completed && !caller.IsAdmin)
            throw new ScenarioException("forbidden");

        var actor = caller.IsAdmin ? AuditActor.Admin(caller.Id) : AuditActor.Client(caller.Id);
        var updated = await work.CommitAsync(async (now, token) =>
        {
            await EnsureActiveAsync(caller, token);
            var booking = await write.FindForTransitionAsync(id, Owner(caller), token)
                ?? throw new ScenarioException("not_found");
            if (booking.Status == target)
                return booking;

            var allowed = target == BookingStatus.Cancelled
                ? (booking.Status is BookingStatus.Pending or BookingStatus.Confirmed) &&
                  (caller.IsAdmin || now < booking.Session.StartsAt)
                : booking.Status == BookingStatus.Confirmed && now >= booking.Session.StartsAt;
            if (!allowed)
                throw new ScenarioException("booking_status_conflict");

            booking.Status = target;
            if (target == BookingStatus.Completed)
                booking.CompletedAt = now;
            return booking;
        }, actor, ct);
        return Map(updated);
    }

    private async Task EnsureActiveAsync(Caller caller, CancellationToken ct)
    {
        var user = await users.FindActiveAsync(caller.Id, ct) ?? throw new ScenarioException("unauthenticated");
        if ((user.Role == UserRole.Admin) != caller.IsAdmin)
            throw new ScenarioException("forbidden");
    }

    private static Booking Match(Booking existing, Guid userId, CreateBookingModel input)
    {
        if (existing.DeletedAt is not null || existing.UserId != userId ||
            existing.SessionId != input.SessionId || existing.PlayerCount != input.PlayerCount)
            throw new ScenarioException("booking_id_conflict");
        return existing;
    }

    private static Guid? Owner(Caller caller) => caller.IsAdmin ? null : caller.Id;

    private static BookingModel Map(Booking x) => new(x.Id, x.SessionId, x.UserId, x.PlayerCount, x.TotalPrice,
        x.Status.ToString().ToLowerInvariant(), x.CompletedAt, x.CreatedAt);
}
