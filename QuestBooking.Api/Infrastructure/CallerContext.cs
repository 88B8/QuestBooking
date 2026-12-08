using System.Security.Claims;
using QuestBooking.Services.Contracts.Exceptions;
using QuestBooking.Services.Contracts.Models.Common;

namespace QuestBooking.Api.Infrastructure;

internal static class CallerContext
{
    public static Caller Get(ClaimsPrincipal principal)
    {
        if (!Guid.TryParse(principal.FindFirstValue("sub"), out var id) || id == Guid.Empty)
            throw new ScenarioException("unauthenticated");
        return new Caller(id, principal.IsInRole("admin"));
    }
}
