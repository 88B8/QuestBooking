using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuestBooking.Api.Infrastructure;
using QuestBooking.Api.Models.RequestApiModels.Catalog;
using QuestBooking.Api.Models.ResponseApiModels.Catalog;
using QuestBooking.Api.Models.ResponseApiModels.Common;
using QuestBooking.Services.Contracts.Models.Catalog;
using QuestBooking.Services.Contracts.Models.Common;
using QuestBooking.Services.Contracts.Services;

namespace QuestBooking.Api.Controllers.Catalog;

[ApiController]
[Authorize(Policy = "Admin")]
[Route("api/v1/admin/quests")]
[ProducesResponseType<ProblemDetails>(401, "application/problem+json")]
[ProducesResponseType<ProblemDetails>(403, "application/problem+json")]
[ProducesResponseType<ProblemDetails>(400, "application/problem+json")]
public sealed class AdminQuestsController(ICatalogService catalog) : ControllerBase
{
    [HttpGet(Name = "AdminListQuests")]
    [ContractInput("limit", "cursor")]
    [ProducesResponseType<PageApiModel<QuestResponseApiModel>>(200)]
    public async Task<ActionResult<PageApiModel<QuestResponseApiModel>>> ListAsync(
        [FromQuery] int limit = 20, [FromQuery] string? cursor = null, CancellationToken ct = default)
    {
        var page = await catalog.ListAsync<QuestModel>(new PageRequest(limit, cursor), CallerContext.Get(User), ct);
        return Ok(ApiMapper.MapPage(page, ApiMapper.Map));
    }

    [HttpGet("{id}", Name = "AdminGetQuest")]
    [ContractInput]
    [ProducesResponseType<QuestResponseApiModel>(200)]
    [ProducesResponseType<ProblemDetails>(404, "application/problem+json")]
    public async Task<ActionResult<QuestResponseApiModel>> GetAsync(Guid id, CancellationToken ct)
    {
        var result = await catalog.GetAsync<QuestModel>(id, true, ct);
        Response.Headers.ETag = ApiInput.Tag(result.Id, result.Version);
        return Ok(ApiMapper.Map(result.Item));
    }

    [HttpPost(Name = "AdminCreateQuest")]
    [ContractInput(JsonBody = true)]
    [ProducesResponseType<QuestResponseApiModel>(201)]
    [ProducesResponseType<ProblemDetails>(409, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(415, "application/problem+json")]
    public async Task<ActionResult<QuestResponseApiModel>> CreateAsync(CreateQuestRequestApiModel input, CancellationToken ct)
    {
        var model = new QuestInput(input.LocationId, input.DifficultyId, input.Title, input.Description, input.DurationMinutes,
            input.MinPlayers, input.MaxPlayers, input.MinAge, input.HasActors, input.IsActive, input.GenreIds);
        var result = await catalog.CreateAsync<QuestModel>(model, CallerContext.Get(User), ct);
        Response.Headers.ETag = ApiInput.Tag(result.Id, result.Version);
        return CreatedAtRoute("AdminGetQuest", new { id = result.Id }, ApiMapper.Map(result.Item));
    }

    [HttpPut("{id}", Name = "AdminUpdateQuest")]
    [ContractInput(JsonBody = true)]
    [ProducesResponseType<QuestResponseApiModel>(200)]
    [ProducesResponseType<ProblemDetails>(404, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(409, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(412, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(415, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(428, "application/problem+json")]
    public async Task<ActionResult<QuestResponseApiModel>> UpdateAsync(Guid id, UpdateQuestRequestApiModel input,
        CancellationToken ct)
    {
        var version = ApiInput.Version(id, Request.Headers.IfMatch);
        var model = new QuestInput(input.LocationId, input.DifficultyId, input.Title, input.Description, input.DurationMinutes,
            input.MinPlayers, input.MaxPlayers, input.MinAge, input.HasActors, input.IsActive, input.GenreIds);
        var result = await catalog.UpdateAsync<QuestModel>(id, version, model, CallerContext.Get(User), ct);
        Response.Headers.ETag = ApiInput.Tag(result.Id, result.Version);
        return Ok(ApiMapper.Map(result.Item));
    }

    [HttpDelete("{id}", Name = "AdminArchiveQuest")]
    [ContractInput(EmptyBody = true)]
    [ProducesResponseType(204)]
    [ProducesResponseType<ProblemDetails>(404, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(409, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(412, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(428, "application/problem+json")]
    public async Task<IActionResult> ArchiveAsync(Guid id, CancellationToken ct)
    {
        var version = ApiInput.Version(id, Request.Headers.IfMatch);
        await catalog.ArchiveAsync<QuestModel>(id, version, CallerContext.Get(User), ct);
        return NoContent();
    }
}
