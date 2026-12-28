using Microsoft.EntityFrameworkCore;
using TekniTek.Api.Common.Persistence;
using TekniTek.Api.Common.Security;
using TekniTek.Api.Contracts;
using TekniTek.Api.Domain.Enums;

namespace TekniTek.Api.Features.Requests;

public sealed record UpdatePaymentMethodRequest(string PaymentMethod);
public sealed record RequestPaymentResponse(string Method, PaymentStatus Status, DateTimeOffset? ConfirmedAt);

public static class RequestPaymentEndpoints
{
    private static readonly string[] AllowedMethods = ["Cash", "Transfer", "YapePlin", "Other"];

    public static IEndpointRouteBuilder MapRequestPaymentEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPut("/api/requests/{requestId:guid}/payment-method", async (
            Guid requestId, UpdatePaymentMethodRequest input, AppDbContext db, CurrentUser user, CancellationToken ct) =>
        {
            var request = await db.ServiceRequests.SingleOrDefaultAsync(x => x.Id == requestId, ct);
            if (request is null) return Results.NotFound();
            if (request.ClientId != user.Id && request.AssignedTechnicianId != user.Id) return Results.Forbid();
            if (!AllowedMethods.Contains(input.PaymentMethod, StringComparer.Ordinal))
                return Results.ValidationProblem(new Dictionary<string, string[]> { ["paymentMethod"] = ["Método de pago no válido."] });
            request.PaymentMethod = input.PaymentMethod;
            await db.SaveChangesAsync(ct);
            return Results.Ok(new RequestPaymentResponse(request.PaymentMethod, request.PaymentStatus, request.PaymentConfirmedAt));
        }).RequireAuthorization().WithName("UpdateRequestPaymentMethod");

        endpoints.MapPost("/api/requests/{requestId:guid}/payment/confirm", async (
            Guid requestId, AppDbContext db, CurrentUser user, CancellationToken ct) =>
        {
            var request = await db.ServiceRequests.SingleOrDefaultAsync(x => x.Id == requestId, ct);
            if (request is null) return Results.NotFound();
            var isClient = request.ClientId == user.Id;
            var isTechnician = request.AssignedTechnicianId == user.Id;
            if (!isClient && !isTechnician) return Results.Forbid();
            if (request.AgreedPrice is null)
                return Results.Problem("No existe un precio acordado para confirmar.", statusCode: StatusCodes.Status409Conflict);
            if (request.PaymentStatus != PaymentStatus.Pending)
                return Results.Conflict(new { code = "payment_already_confirmed", message = "El estado del pago ya fue confirmado." });

            request.PaymentStatus = isClient ? PaymentStatus.ConfirmedByClient : PaymentStatus.ConfirmedByTechnician;
            request.PaymentConfirmedAt = DateTimeOffset.UtcNow;
            request.PaymentConfirmedBy = user.Id;
            await db.SaveChangesAsync(ct);
            return Results.Ok(new RequestPaymentResponse(request.PaymentMethod, request.PaymentStatus, request.PaymentConfirmedAt));
        }).RequireAuthorization().WithName("ConfirmRequestPayment");
        return endpoints;
    }
}
