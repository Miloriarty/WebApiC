using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.JsonWebTokens;

namespace WebApi.Auth;

public static class AuthExtensions
{
    public static int? GetUserId(this ClaimsPrincipal user) =>
        int.TryParse(user.FindFirstValue(JwtRegisteredClaimNames.Sub), out var id) ? id : null;

    public static async Task<bool> IsOwnerOrAdminAsync(
        this IAuthorizationService authorization, ClaimsPrincipal user, IOwnedResource resource) =>
        (await authorization.AuthorizeAsync(user, resource, Policies.OwnerOrAdmin)).Succeeded;
}
