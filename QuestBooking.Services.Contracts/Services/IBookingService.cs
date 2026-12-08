using QuestBooking.Services.Contracts.Models.Bookings;
using QuestBooking.Services.Contracts.Models.Common;

namespace QuestBooking.Services.Contracts.Services;

public interface IBookingService
{
    Task<Page<BookingModel>> ListAsync(Caller caller, string? status, Guid? sessionId, PageRequest page, CancellationToken ct);
    Task<BookingModel> GetAsync(Caller caller, Guid id, CancellationToken ct);
    Task<BookingResult> CreateAsync(Caller caller, CreateBookingModel input, CancellationToken ct);
    Task<BookingModel> CancelAsync(Caller caller, Guid id, CancellationToken ct);
    Task<BookingModel> CompleteAsync(Caller caller, Guid id, CancellationToken ct);
}
