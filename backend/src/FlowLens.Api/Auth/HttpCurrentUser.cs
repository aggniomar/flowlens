using System.Security.Claims;
using FlowLens.Application.Common;
using Microsoft.IdentityModel.JsonWebTokens;

namespace FlowLens.Api.Auth;

/// <summary>Reads the current user from the JWT <c>sub</c> claim of the HTTP request.</summary>
public sealed class HttpCurrentUser(IHttpContextAccessor httpContextAccessor) : ICurrentUser
{
    public Guid? UserId =>
        Guid.TryParse(httpContextAccessor.HttpContext?.User.FindFirstValue(JwtRegisteredClaimNames.Sub), out var id)
            ? id
            : null;
}
