using Microsoft.AspNetCore.Mvc;
using QuestBooking.Api.Infrastructure;
using QuestBooking.Api.Models.ResponseApiModels.Catalog;
using QuestBooking.Api.Models.ResponseApiModels.Common;
using QuestBooking.Api.Models.ResponseApiModels.Scheduling;
using QuestBooking.Services.Contracts.Models.Catalog;
using QuestBooking.Services.Contracts.Models.Common;
using QuestBooking.Services.Contracts.Services;

namespace QuestBooking.Api.Controllers.Catalog;

[ApiController]
[Route("api/v1")]
[ProducesResponseType<ProblemDetails>(400, "application/problem+json")]
public sealed class CatalogController(ICatalogService catalog) : ControllerBase
{
    [HttpGet("locations", Name = "ListLocations")]
    [ContractInput("limit", "cursor")]
    [ProducesResponseType<PageApiModel<LocationResponseApiModel>>(200)]
    public async Task<ActionResult<PageApiModel<LocationResponseApiModel>>> LocationsAsync(
        [FromQuery] int limit = 20, [FromQuery] string? cursor = null, CancellationToken ct = default)
    {
        var result = await catalog.ListAsync<LocationModel>(new PageRequest(limit, cursor), null, ct);
        return Ok(ApiMapper.MapPage(result, ApiMapper.Map));
    }

    [HttpGet("difficulties", Name = "ListDifficulties")]
    [ContractInput("limit", "cursor")]
    [ProducesResponseType<PageApiModel<DifficultyResponseApiModel>>(200)]
    public async Task<ActionResult<PageApiModel<DifficultyResponseApiModel>>> DifficultiesAsync(
        [FromQuery] int limit = 20, [FromQuery] string? cursor = null, CancellationToken ct = default)
    {
        var result = await catalog.ListAsync<DifficultyModel>(new PageRequest(limit, cursor), null, ct);
        return Ok(ApiMapper.MapPage(result, ApiMapper.Map));
    }

    [HttpGet("genres", Name = "ListGenres")]
    [ContractInput("limit", "cursor")]
    [ProducesResponseType<PageApiModel<GenreResponseApiModel>>(200)]
    public async Task<ActionResult<PageApiModel<GenreResponseApiModel>>> GenresAsync(
        [FromQuery] int limit = 20, [FromQuery] string? cursor = null, CancellationToken ct = default)
    {
        var result = await catalog.ListAsync<GenreModel>(new PageRequest(limit, cursor), null, ct);
        return Ok(ApiMapper.MapPage(result, ApiMapper.Map));
    }

    [HttpGet("quests", Name = "ListQuests")]
    [ContractInput("limit", "cursor", "city", "difficultyId", "genreId")]
    [ProducesResponseType<PageApiModel<QuestResponseApiModel>>(200)]
    public async Task<ActionResult<PageApiModel<QuestResponseApiModel>>> QuestsAsync(
        [FromQuery] string? city = null, [FromQuery] Guid? difficultyId = null, [FromQuery] Guid? genreId = null,
        [FromQuery] int limit = 20, [FromQuery] string? cursor = null, CancellationToken ct = default)
    {
        var query = new QuestQuery(city, difficultyId, genreId);
        var result = await catalog.ListQuestsAsync(query, new PageRequest(limit, cursor), ct);
        return Ok(ApiMapper.MapPage(result, ApiMapper.Map));
    }

    [HttpGet("quests/{id}", Name = "GetQuest")]
    [ContractInput]
    [ProducesResponseType<QuestResponseApiModel>(200)]
    [ProducesResponseType<ProblemDetails>(404, "application/problem+json")]
    public async Task<ActionResult<QuestResponseApiModel>> QuestAsync(Guid id, CancellationToken ct)
    {
        var result = await catalog.GetAsync<QuestModel>(id, false, ct);
        return Ok(ApiMapper.Map(result.Item));
    }

    [HttpGet("quests/{id}/sessions", Name = "ListAvailableSessions")]
    [ContractInput("limit", "cursor", "from", "to")]
    [ProducesResponseType<PageApiModel<SessionResponseApiModel>>(200)]
    [ProducesResponseType<ProblemDetails>(404, "application/problem+json")]
    public async Task<ActionResult<PageApiModel<SessionResponseApiModel>>> SessionsAsync(
        Guid id, [FromQuery] string from, [FromQuery] string to, [FromQuery] int limit = 20,
        [FromQuery] string? cursor = null, CancellationToken ct = default)
    {
        var result = await catalog.ListAvailableSessionsAsync(id, ApiInput.Timestamp(from), ApiInput.Timestamp(to),
            new PageRequest(limit, cursor), ct);
        return Ok(ApiMapper.MapPage(result, ApiMapper.Map));
    }
}
