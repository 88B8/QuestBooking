using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.IdentityModel.Tokens;

namespace QuestBooking.Api.Infrastructure;

public sealed class JwtTokens(string issuer, string audience, SecurityKey key, TimeProvider clock)
{
    public const int LifetimeSeconds = 900;

    public string Create(Guid userId)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var token = new JwtSecurityToken(issuer, audience,
            [new Claim(JwtRegisteredClaimNames.Sub, userId.ToString("D")),
             new Claim(JwtRegisteredClaimNames.Iat, EpochTime.GetIntDate(now).ToString(
                 System.Globalization.CultureInfo.InvariantCulture), ClaimValueTypes.Integer64)],
            notBefore: now, expires: now.AddSeconds(LifetimeSeconds),
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));
        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
