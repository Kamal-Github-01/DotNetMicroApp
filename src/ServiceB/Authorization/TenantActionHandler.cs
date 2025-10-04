using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using System.Threading.Tasks;

namespace ServiceB.Authorization
{
    public class TenantRequirement : IAuthorizationRequirement
    {
        public string Tenant { get; }
        public TenantRequirement(string tenant) => Tenant = tenant;
    }

    public class TenantActionHandler : AuthorizationHandler<TenantRequirement>
    {
        protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, TenantRequirement requirement)
        {
            if (context.User.HasClaim("tenant", requirement.Tenant))
            {
                context.Succeed(requirement);
            }
            return Task.CompletedTask;
        }
    }
}
