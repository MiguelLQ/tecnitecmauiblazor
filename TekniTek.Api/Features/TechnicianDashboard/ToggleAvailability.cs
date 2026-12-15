using Microsoft.EntityFrameworkCore;
using TekniTek.Api.Common.Persistence;
using TekniTek.Api.Common.Security;
using TekniTek.Api.Contracts;

namespace TekniTek.Api.Features.TechnicianDashboard;

public sealed class ToggleAvailabilityHandler(AppDbContext db, CurrentUser currentUser)
{
    public async Task<TechnicianAvailabilityResponse?> HandleAsync(bool isAvailable, CancellationToken ct)
    {
        var profile = await db.TechnicianProfiles.SingleOrDefaultAsync(x => x.UserId == currentUser.Id, ct);
        if (profile is null)
            return null;
        profile.IsAvailable = isAvailable;
        profile.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        return new TechnicianAvailabilityResponse(profile.IsAvailable);
    }
}

public static class ToggleAvailabilityEndpoint
{
    public static IEndpointRouteBuilder MapToggleAvailability(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPatch("/api/technician/availability", async Task<IResult> (
            ToggleAvailabilityRequest request, ToggleAvailabilityHandler handler, CancellationToken ct) =>
        {
            var result = await handler.HandleAsync(request.IsAvailable, ct);
            return result is null ? TypedResults.NotFound() : TypedResults.Ok(result);
        })
        .RequireAuthorization("Technician")
        .WithName("ToggleTechnicianAvailability")
        .WithSummary("Update technician availability")
        .WithDescription("Persists the availability of the authenticated technician.")
        .Produces<TechnicianAvailabilityResponse>()
        .Produces(StatusCodes.Status404NotFound);
        return endpoints;
    }
}