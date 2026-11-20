using Microsoft.AspNetCore.Authorization;

namespace WebApi.Auth;

public interface IOwnedResource
{
    int OwnerId { get; }
}

public record OwnedBy(int OwnerId) : IOwnedResource;

public class OwnerOrAdminRequirement : IAuthorizationRequirement;

public class OwnerOrAdminHandler : AuthorizationHandler<OwnerOrAdminRequirement, IOwnedResource>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context, OwnerOrAdminRequirement requirement, IOwnedResource resource)
    {
        if (context.User.IsInRole(Roles.Admin) || context.User.GetUserId() == resource.OwnerId)
            context.Succeed(requirement);

        return Task.CompletedTask;
    }
}
