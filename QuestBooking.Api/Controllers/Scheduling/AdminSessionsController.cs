using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuestBooking.Api.Infrastructure;
using QuestBooking.Api.Models.RequestApiModels.Scheduling;
using QuestBooking.Api.Models.ResponseApiModels.Scheduling;
using QuestBooking.Api.Models.ResponseApiModels.Common;
using QuestBooking.Services.Contracts.Models.Scheduling;
using QuestBooking.Services.Contracts.Models.Common;
using QuestBooking.Services.Contracts.Services;

namespace QuestBooking.Api.Controllers.Scheduling;

[ApiController]
[Authorize(Policy = "Admin")]
[Route("api/v1/admin/sessions")]
[ProducesResponseType<ProblemDetails>(401, "application/problem+json")]
[ProducesResponseType<ProblemDetails>(403, "application/problem+json")]
[ProducesResponseType<ProblemDetails>(400, "application/problem+json")]
public sealed class AdminSessionsController(ICatalogService catalog) : ControllerBase
{
    [HttpGet(Name = "AdminListSessions")]
    [ContractInput("limit", "cursor")]
    [ProducesResponseType<PageApiModel<SessionResponseApiModel>>(200)]
    public async Task<ActionResult<PageApiModel<SessionResponseApiModel>>> ListAsync(
        [FromQuery] int limit = 20, [FromQuery] string? cursor = null, CancellationToken ct = default)
    {
        var page = await catalog.ListAsync<SessionModel>(new PageRequest(limit, cursor), CallerContext.Get(User), ct);
        return Ok(ApiMapper.MapPage(page, ApiMapper.Map));
    }

    [HttpGet("{id}", Name = "AdminGetSession")]
    [ContractInput]
    [ProducesResponseType<SessionResponseApiModel>(200)]
    [ProducesResponseType<ProblemDetails>(404, "application/problem+json")]
    public async Task<ActionResult<SessionResponseApiModel>> GetAsync(Guid id, CancellationToken ct)
    {
        var result = await catalog.GetAsync<SessionModel>(id, true, ct);
        Response.Headers.ETag = ApiInput.Tag(result.Id, result.Version);
        return Ok(ApiMapper.Map(result.Item));
    }

    [HttpPost(Name = "AdminCreateSession")]
    [ContractInput(JsonBody = true)]
    [ProducesResponseType<SessionResponseApiModel>(201)]
    [ProducesResponseType<ProblemDetails>(409, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(415, "application/problem+json")]
    public async Task<ActionResult<SessionResponseApiModel>> CreateAsync(CreateSessionRequestApiModel input, CancellationToken ct)
    {
        var model = new SessionInput(input.QuestId, input.StartsAt, ApiInput.Money(input.PriceKopecks), input.IsOpen);
        var result = await catalog.CreateAsync<SessionModel>(model, CallerContext.Get(User), ct);
        Response.Headers.ETag = ApiInput.Tag(result.Id, result.Version);
        return CreatedAtRoute("AdminGetSession", new { id = result.Id }, ApiMapper.Map(result.Item));
    }

    [HttpPut("{id}", Name = "AdminUpdateSession")]
    [ContractInput(JsonBody = true)]
    [ProducesResponseType<SessionResponseApiModel>(200)]
    [ProducesResponseType<ProblemDetails>(404, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(409, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(412, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(415, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(428, "application/problem+json")]
    public async Task<ActionResult<SessionResponseApiModel>> UpdateAsync(Guid id, UpdateSessionRequestApiModel input,
        CancellationToken ct)
    {
        var version = ApiInput.Version(id, Request.Headers.IfMatch);
        var model = new UpdateSessionInput(ApiInput.Money(input.PriceKopecks), input.IsOpen);
        var result = await catalog.UpdateAsync<SessionModel>(id, version, model, CallerContext.Get(User), ct);
        Response.Headers.ETag = ApiInput.Tag(result.Id, result.Version);
        return Ok(ApiMapper.Map(result.Item));
    }

    [HttpDelete("{id}", Name = "AdminArchiveSession")]
    [ContractInput(EmptyBody = true)]
    [ProducesResponseType(204)]
    [ProducesResponseType<ProblemDetails>(404, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(409, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(412, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(428, "application/problem+json")]
    public async Task<IActionResult> ArchiveAsync(Guid id, CancellationToken ct)
    {
        var version = ApiInput.Version(id, Request.Headers.IfMatch);
        await catalog.ArchiveAsync<SessionModel>(id, version, CallerContext.Get(User), ct);
        return NoContent();
    }
}
