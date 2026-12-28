using Microsoft.EntityFrameworkCore;
using TekniTek.Api.Common.Persistence;
using TekniTek.Api.Common.Security;

namespace TekniTek.Api.Features.Requests;

public sealed record RequestRouteResponse(double DistanceKm, int EstimatedMinutes, bool IsApproximate, string Provider);

public static class GetRequestRouteEndpoint
{
    public static IEndpointRouteBuilder MapGetRequestRoute(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/requests/{requestId:guid}/route", async (
            Guid requestId, AppDbContext db, CurrentUser user, CancellationToken ct) =>
        {
            var request = await db.ServiceRequests.AsNoTracking()
                .Where(x => x.Id == requestId)
                .Select(x => new { x.ClientId, x.AssignedTechnicianId, x.Location })
                .SingleOrDefaultAsync(ct);
            if (request is null || (request.ClientId != user.Id && request.AssignedTechnicianId != user.Id))
                return Results.NotFound();

            var origin = await db.TechnicianProfiles.AsNoTracking()
                .Where(x => x.UserId == user.Id)
                .Select(x => x.CurrentLocation)
                .SingleOrDefaultAsync(ct);
            if (origin is null || request.Location is null)
                return Results.Problem("No hay coordenadas suficientes para calcular la ruta.", statusCode: StatusCodes.Status409Conflict);

            var distance = HaversineKm(origin.Y, origin.X, request.Location.Y, request.Location.X);
            return Results.Ok(new RequestRouteResponse(
                Math.Round(distance, 2),
                Math.Max(1, (int)Math.Ceiling(distance / 30d * 60d)),
                true,
                "straight-line"));
        })
        .RequireAuthorization()
        .WithName("GetRequestRoute")
        .WithSummary("Estimate route to a request")
        .WithDescription("Returns a straight-line estimate until a road-routing provider is configured; it is never presented as turn-by-turn navigation.");
        return endpoints;
    }

    private static double HaversineKm(double lat1, double lon1, double lat2, double lon2)
    {
        const double earthRadiusKm = 6371;
        var dLat = Degrees(lat2 - lat1);
        var dLon = Degrees(lon2 - lon1);
        var a = Math.Pow(Math.Sin(dLat / 2), 2)
            + Math.Cos(Degrees(lat1)) * Math.Cos(Degrees(lat2)) * Math.Pow(Math.Sin(dLon / 2), 2);
        return earthRadiusKm * 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
    }

    private static double Degrees(double value) => value * Math.PI / 180d;
}
