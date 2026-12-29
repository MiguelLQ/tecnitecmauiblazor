using TekniTek.Api.Common.Realtime;
using TekniTek.Api.Features.Auth;
using TekniTek.Api.Features.Admin;
using TekniTek.Api.Features.Categories;
using TekniTek.Api.Features.Chat;
using TekniTek.Api.Features.ClientDashboard;
using TekniTek.Api.Features.Proposals;
using TekniTek.Api.Features.Reviews;
using TekniTek.Api.Features.Requests;
using TekniTek.Api.Features.Technicians;
using TekniTek.Api.Features.TechnicianDashboard;
using TekniTek.Api.Features.Tracking;
using Microsoft.EntityFrameworkCore;
using TekniTek.Api.Common.Persistence;
using TekniTek.Api.Features.Platform;
using TekniTek.Api.Features.Notifications;

namespace TekniTek.Api.Common.Extensions;

public static class EndpointExtensions
{
    public static WebApplication MapTekniTekEndpoints(this WebApplication app)
    {
        app.MapGet("/health", () => Results.Ok(new { status = "ok", service = "TekniTek.Api" })).WithName("Health");
        app.MapGet("/health/ready", async (AppDbContext db, CancellationToken ct) =>
        {
            try
            {
                return await db.Database.CanConnectAsync(ct)
                    ? Results.Ok(new { status = "ready" })
                    : Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
            }
            catch
            {
                return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
            }
        }).WithName("Readiness");
        app.MapPlatformCapabilities(app.Configuration);
        app.MapNotificationEndpoints();
        app.MapAuthEndpoints();
        app.MapAdminEndpoints();
        app.MapCategoryEndpoints();
        app.MapClientDashboardEndpoints();
        app.MapTechnicianDashboardEndpoints();
        app.MapRequestEndpoints();
        app.MapGetRequestRoute();
        app.MapRequestPaymentEndpoints();
        app.MapProposalEndpoints();
        app.MapTechnicianEndpoints();
        app.MapReviewEndpoints();
        app.MapChatEndpoints();
        app.MapUpdateLocationEndpoints();
        app.MapUpdateServiceStatusEndpoints();
        app.MapConfirmServiceCompletionEndpoints();
        app.MapHub<TrackingHub>("/hubs/tracking").RequireAuthorization();
        app.MapHub<ChatHub>("/hubs/chat").RequireAuthorization();
        return app;
    }
}
