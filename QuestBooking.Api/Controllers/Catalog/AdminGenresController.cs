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
[Route("api/v1/admin/genres")]
[ProducesResponseType<ProblemDetails>(401, "application/problem+json")]
[ProducesResponseType<ProblemDetails>(403, "application/problem+json")]
[ProducesResponseType<ProblemDetails>(400, "application/problem+json")]
public sealed class AdminGenresController(ICatalogService catalog) : ControllerBase
{
    [HttpGet(Name = "AdminListGenres")]
    [ContractInput("limit", "cursor")]
    [ProducesResponseType<PageApiModel<GenreResponseApiModel>>(200)]
    public async Task<ActionResult<PageApiModel<GenreResponseApiModel>>> ListAsync(
        [FromQuery] int limit = 20, [FromQuery] string? cursor = null, CancellationToken ct = default)
    {
        var page = await catalog.ListAsync<GenreModel>(new PageRequest(limit, cursor), CallerContext.Get(User), ct);
        return Ok(ApiMapper.MapPage(page, ApiMapper.Map));
    }

    [HttpGet("{id}", Name = "AdminGetGenre")]
    [ContractInput]
    [ProducesResponseType<GenreResponseApiModel>(200)]
    [ProducesResponseType<ProblemDetails>(404, "application/problem+json")]
    public async Task<ActionResult<GenreResponseApiModel>> GetAsync(Guid id, CancellationToken ct)
    {
        var result = await catalog.GetAsync<GenreModel>(id, true, ct);
        Response.Headers.ETag = ApiInput.Tag(result.Id, result.Version);
        return Ok(ApiMapper.Map(result.Item));
    }

    [HttpPost(Name = "AdminCreateGenre")]
    [ContractInput(JsonBody = true)]
    [ProducesResponseType<GenreResponseApiModel>(201)]
    [ProducesResponseType<ProblemDetails>(409, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(415, "application/problem+json")]
    public async Task<ActionResult<GenreResponseApiModel>> CreateAsync(NameRequestApiModel input, CancellationToken ct)
    {
        var model = new NameInput(input.Name);
        var result = await catalog.CreateAsync<GenreModel>(model, CallerContext.Get(User), ct);
        Response.Headers.ETag = ApiInput.Tag(result.Id, result.Version);
        return CreatedAtRoute("AdminGetGenre", new { id = result.Id }, ApiMapper.Map(result.Item));
    }

    [HttpPut("{id}", Name = "AdminUpdateGenre")]
    [ContractInput(JsonBody = true)]
    [ProducesResponseType<GenreResponseApiModel>(200)]
    [ProducesResponseType<ProblemDetails>(404, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(409, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(412, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(415, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(428, "application/problem+json")]
    public async Task<ActionResult<GenreResponseApiModel>> UpdateAsync(Guid id, NameRequestApiModel input,
        CancellationToken ct)
    {
        var version = ApiInput.Version(id, Request.Headers.IfMatch);
        var model = new NameInput(input.Name);
        var result = await catalog.UpdateAsync<GenreModel>(id, version, model, CallerContext.Get(User), ct);
        Response.Headers.ETag = ApiInput.Tag(result.Id, result.Version);
        return Ok(ApiMapper.Map(result.Item));
    }

    [HttpDelete("{id}", Name = "AdminArchiveGenre")]
    [ContractInput(EmptyBody = true)]
    [ProducesResponseType(204)]
    [ProducesResponseType<ProblemDetails>(404, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(409, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(412, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(428, "application/problem+json")]
    public async Task<IActionResult> ArchiveAsync(Guid id, CancellationToken ct)
    {
        var version = ApiInput.Version(id, Request.Headers.IfMatch);
        await catalog.ArchiveAsync<GenreModel>(id, version, CallerContext.Get(User), ct);
        return NoContent();
    }
}
