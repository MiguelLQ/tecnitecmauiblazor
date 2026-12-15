using System.Security.Claims;

namespace TekniTek.Api.Common.Security;

public sealed class CurrentUser(IHttpContextAccessor accessor)
{
    public Guid Id
    {
        get
        {
            var value = accessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!Guid.TryParse(value, out var id))
                throw new InvalidOperationException("The authenticated user identifier claim is missing or invalid.");
            return id;
        }
    }

    public bool IsInRole(string role) => accessor.HttpContext?.User.IsInRole(role) == true;
}