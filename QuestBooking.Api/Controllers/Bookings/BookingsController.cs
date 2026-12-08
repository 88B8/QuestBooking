using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuestBooking.Api.Infrastructure;
using QuestBooking.Api.Models.RequestApiModels.Bookings;
using QuestBooking.Api.Models.ResponseApiModels.Bookings;
using QuestBooking.Api.Models.ResponseApiModels.Common;
using QuestBooking.Services.Contracts.Models.Bookings;
using QuestBooking.Services.Contracts.Models.Common;
using QuestBooking.Services.Contracts.Services;

namespace QuestBooking.Api.Controllers.Bookings;

[ApiController]
[Authorize(Policy = "Client")]
[Route("api/v1/bookings")]
[ProducesResponseType<ProblemDetails>(400, "application/problem+json")]
[ProducesResponseType<ProblemDetails>(401, "application/problem+json")]
[ProducesResponseType<ProblemDetails>(403, "application/problem+json")]
public sealed class BookingsController(IBookingService bookings) : ControllerBase
{
    [HttpGet(Name = "ListMyBookings")]
    [ContractInput("limit", "cursor")]
    [ProducesResponseType<PageApiModel<BookingResponseApiModel>>(200)]
    public async Task<ActionResult<PageApiModel<BookingResponseApiModel>>> ListAsync(
        [FromQuery] int limit = 20, [FromQuery] string? cursor = null, CancellationToken ct = default)
    {
        var result = await bookings.ListAsync(CallerContext.Get(User), null, null,
            new PageRequest(limit, cursor), ct);
        return Ok(ApiMapper.MapPage(result, ApiMapper.Map));
    }

    [HttpGet("{id}", Name = "GetMyBooking")]
    [ContractInput]
    [ProducesResponseType<BookingResponseApiModel>(200)]
    [ProducesResponseType<ProblemDetails>(404, "application/problem+json")]
    public async Task<ActionResult<BookingResponseApiModel>> GetAsync(Guid id, CancellationToken ct) =>
        Ok(ApiMapper.Map(await bookings.GetAsync(CallerContext.Get(User), id, ct)));

    [HttpPost(Name = "CreateBooking")]
    [ContractInput(JsonBody = true)]
    [ProducesResponseType<BookingResponseApiModel>(200)]
    [ProducesResponseType<BookingResponseApiModel>(201)]
    [ProducesResponseType<ProblemDetails>(404, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(409, "application/problem+json")]
    public async Task<ActionResult<BookingResponseApiModel>> CreateAsync(CreateBookingRequestApiModel input, CancellationToken ct)
    {
        var result = await bookings.CreateAsync(CallerContext.Get(User),
            new CreateBookingModel(input.Id, input.SessionId, input.PlayerCount), ct);
        var response = ApiMapper.Map(result.Item);
        return result.Created ? CreatedAtRoute("GetMyBooking", new { id = response.Id }, response) : Ok(response);
    }

    [HttpPost("{id}/cancel", Name = "CancelMyBooking")]
    [ContractInput(EmptyBody = true)]
    [ProducesResponseType<BookingResponseApiModel>(200)]
    [ProducesResponseType<ProblemDetails>(404, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(409, "application/problem+json")]
    public async Task<ActionResult<BookingResponseApiModel>> CancelAsync(Guid id, CancellationToken ct) =>
        Ok(ApiMapper.Map(await bookings.CancelAsync(CallerContext.Get(User), id, ct)));
}
