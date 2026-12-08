using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using QuestBooking.Api.Infrastructure;
using QuestBooking.Api.Models.RequestApiModels.Identity;
using QuestBooking.Api.Models.ResponseApiModels.Identity;
using QuestBooking.Services.Contracts.Exceptions;
using QuestBooking.Services.Contracts.Models.Identity;
using QuestBooking.Services.Contracts.Services;

namespace QuestBooking.Api.Controllers.Identity;

[ApiController]
[Route("api/v1")]
[ProducesResponseType<ProblemDetails>(400, "application/problem+json")]
public sealed class IdentityController(IIdentityService identity, JwtTokens tokens) : ControllerBase
{
    [HttpPost("auth/register", Name = "Register")]
    [ContractInput(JsonBody = true)]
    [EnableRateLimiting("auth-ip")]
    [RequestSizeLimit(8192)]
    [ProducesResponseType<UserResponseApiModel>(201)]
    [ProducesResponseType<ProblemDetails>(409, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(429, "application/problem+json")]
    public async Task<ActionResult<UserResponseApiModel>> RegisterAsync(RegisterRequestApiModel input, CancellationToken ct)
    {
        var result = await identity.RegisterAsync(
            new RegisterModel(input.Login, input.Password, input.FullName, input.Email, input.Phone), ct);
        return CreatedAtRoute("GetCurrentUser", ApiMapper.Map(result));
    }

    [HttpPost("auth/login", Name = "Login")]
    [ContractInput(JsonBody = true)]
    [EnableRateLimiting("auth-ip")]
    [RequestSizeLimit(8192)]
    [ProducesResponseType<TokenResponseApiModel>(200)]
    [ProducesResponseType<ProblemDetails>(401, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(429, "application/problem+json")]
    public async Task<ActionResult<TokenResponseApiModel>> LoginAsync(LoginRequestApiModel input,
        CancellationToken ct)
    {
        var result = await identity.LoginAsync(new LoginModel(input.Login, input.Password), ct);
        return Ok(new TokenResponseApiModel(tokens.Create(result.Id), "Bearer", JwtTokens.LifetimeSeconds));
    }

    [Authorize]
    [HttpGet("users/me", Name = "GetCurrentUser")]
    [ContractInput]
    [ProducesResponseType<UserResponseApiModel>(200)]
    [ProducesResponseType<ProblemDetails>(401, "application/problem+json")]
    public async Task<ActionResult<UserResponseApiModel>> MeAsync(CancellationToken ct)
    {
        var user = await identity.FindCurrentAsync(CallerContext.Get(User).Id, ct)
            ?? throw new ScenarioException("unauthenticated");
        return Ok(ApiMapper.Map(user));
    }
}
