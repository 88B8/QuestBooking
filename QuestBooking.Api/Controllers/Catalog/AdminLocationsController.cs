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
[Route("api/v1/admin/locations")]
[ProducesResponseType<ProblemDetails>(401, "application/problem+json")]
[ProducesResponseType<ProblemDetails>(403, "application/problem+json")]
[ProducesResponseType<ProblemDetails>(400, "application/problem+json")]
public sealed class AdminLocationsController(ICatalogService catalog) : ControllerBase
{
    [HttpGet(Name = "AdminListLocations")]
    [ContractInput("limit", "cursor")]
    [ProducesResponseType<PageApiModel<LocationResponseApiModel>>(200)]
    public async Task<ActionResult<PageApiModel<LocationResponseApiModel>>> ListAsync(
        [FromQuery] int limit = 20, [FromQuery] string? cursor = null, CancellationToken ct = default)
    {
        var page = await catalog.ListAsync<LocationModel>(new PageRequest(limit, cursor), CallerContext.Get(User), ct);
        return Ok(ApiMapper.MapPage(page, ApiMapper.Map));
    }

    [HttpGet("{id}", Name = "AdminGetLocation")]
    [ContractInput]
    [ProducesResponseType<LocationResponseApiModel>(200)]
    [ProducesResponseType<ProblemDetails>(404, "application/problem+json")]
    public async Task<ActionResult<LocationResponseApiModel>> GetAsync(Guid id, CancellationToken ct)
    {
        var result = await catalog.GetAsync<LocationModel>(id, true, ct);
        Response.Headers.ETag = ApiInput.Tag(result.Id, result.Version);
        return Ok(ApiMapper.Map(result.Item));
    }

    [HttpPost(Name = "AdminCreateLocation")]
    [ContractInput(JsonBody = true)]
    [ProducesResponseType<LocationResponseApiModel>(201)]
    [ProducesResponseType<ProblemDetails>(409, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(415, "application/problem+json")]
    public async Task<ActionResult<LocationResponseApiModel>> CreateAsync(CreateLocationRequestApiModel input, CancellationToken ct)
    {
        var model = new LocationInput(input.Name, input.City, input.Address, input.Metro, input.MapUrl, input.ContactPhone);
        var result = await catalog.CreateAsync<LocationModel>(model, CallerContext.Get(User), ct);
        Response.Headers.ETag = ApiInput.Tag(result.Id, result.Version);
        return CreatedAtRoute("AdminGetLocation", new { id = result.Id }, ApiMapper.Map(result.Item));
    }

    [HttpPut("{id}", Name = "AdminUpdateLocation")]
    [ContractInput(JsonBody = true)]
    [ProducesResponseType<LocationResponseApiModel>(200)]
    [ProducesResponseType<ProblemDetails>(404, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(409, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(412, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(415, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(428, "application/problem+json")]
    public async Task<ActionResult<LocationResponseApiModel>> UpdateAsync(Guid id, UpdateLocationRequestApiModel input,
        CancellationToken ct)
    {
        var version = ApiInput.Version(id, Request.Headers.IfMatch);
        var model = new LocationInput(input.Name, input.City, input.Address, input.Metro, input.MapUrl, input.ContactPhone);
        var result = await catalog.UpdateAsync<LocationModel>(id, version, model, CallerContext.Get(User), ct);
        Response.Headers.ETag = ApiInput.Tag(result.Id, result.Version);
        return Ok(ApiMapper.Map(result.Item));
    }

    [HttpDelete("{id}", Name = "AdminArchiveLocation")]
    [ContractInput(EmptyBody = true)]
    [ProducesResponseType(204)]
    [ProducesResponseType<ProblemDetails>(404, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(409, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(412, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(428, "application/problem+json")]
    public async Task<IActionResult> ArchiveAsync(Guid id, CancellationToken ct)
    {
        var version = ApiInput.Version(id, Request.Headers.IfMatch);
        await catalog.ArchiveAsync<LocationModel>(id, version, CallerContext.Get(User), ct);
        return NoContent();
    }
}
