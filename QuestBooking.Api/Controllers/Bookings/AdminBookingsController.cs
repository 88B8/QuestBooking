using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuestBooking.Api.Infrastructure;
using QuestBooking.Api.Models.ResponseApiModels.Bookings;
using QuestBooking.Api.Models.ResponseApiModels.Common;
using QuestBooking.Services.Contracts.Models.Common;
using QuestBooking.Services.Contracts.Services;

namespace QuestBooking.Api.Controllers.Bookings;

[ApiController]
[Authorize(Policy = "Admin")]
[Route("api/v1/admin/bookings")]
[ProducesResponseType<ProblemDetails>(400, "application/problem+json")]
[ProducesResponseType<ProblemDetails>(401, "application/problem+json")]
[ProducesResponseType<ProblemDetails>(403, "application/problem+json")]
public sealed class AdminBookingsController(IBookingService bookings) : ControllerBase
{
    [HttpGet(Name = "AdminListBookings")]
    [ContractInput("limit", "cursor", "status", "sessionId")]
    [ProducesResponseType<PageApiModel<BookingResponseApiModel>>(200)]
    public async Task<ActionResult<PageApiModel<BookingResponseApiModel>>> ListAsync(
        [FromQuery] int limit = 20, [FromQuery] string? cursor = null,
        [FromQuery] string? status = null, [FromQuery] Guid? sessionId = null, CancellationToken ct = default)
    {
        var result = await bookings.ListAsync(CallerContext.Get(User), status, sessionId,
            new PageRequest(limit, cursor), ct);
        return Ok(ApiMapper.MapPage(result, ApiMapper.Map));
    }

    [HttpGet("{id}", Name = "AdminGetBooking")]
    [ContractInput]
    [ProducesResponseType<BookingResponseApiModel>(200)]
    [ProducesResponseType<ProblemDetails>(404, "application/problem+json")]
    public async Task<ActionResult<BookingResponseApiModel>> GetAsync(Guid id, CancellationToken ct) =>
        Ok(ApiMapper.Map(await bookings.GetAsync(CallerContext.Get(User), id, ct)));

    [HttpPost("{id}/cancel", Name = "AdminCancelBooking")]
    [ContractInput(EmptyBody = true)]
    [ProducesResponseType<BookingResponseApiModel>(200)]
    [ProducesResponseType<ProblemDetails>(404, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(409, "application/problem+json")]
    public async Task<ActionResult<BookingResponseApiModel>> CancelAsync(Guid id, CancellationToken ct) =>
        Ok(ApiMapper.Map(await bookings.CancelAsync(CallerContext.Get(User), id, ct)));

    [HttpPost("{id}/complete", Name = "AdminCompleteBooking")]
    [ContractInput(EmptyBody = true)]
    [ProducesResponseType<BookingResponseApiModel>(200)]
    [ProducesResponseType<ProblemDetails>(404, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(409, "application/problem+json")]
    public async Task<ActionResult<BookingResponseApiModel>> CompleteAsync(Guid id, CancellationToken ct) =>
        Ok(ApiMapper.Map(await bookings.CompleteAsync(CallerContext.Get(User), id, ct)));
}
