using FluentValidation;
using TekniTek.Api.Contracts;

namespace TekniTek.Api.Features.Auth;

public sealed class RegisterClientValidator : AbstractValidator<RegisterClientRequest>
{
    public RegisterClientValidator()
    {
        RuleFor(x => x.FullName).NotEmpty().Must(x => !string.IsNullOrWhiteSpace(x)).MaximumLength(120);
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(160);
        RuleFor(x => x.Password).NotEmpty().MinimumLength(12).MaximumLength(256)
            .Matches("[A-Z]").WithMessage("Password must contain an uppercase letter.")
            .Matches("[a-z]").WithMessage("Password must contain a lowercase letter.")
            .Matches("[0-9]").WithMessage("Password must contain a number.")
            .Matches("[^a-zA-Z0-9]").WithMessage("Password must contain a symbol.");
        RuleFor(x => x.Phone).NotEmpty().Must(x => !string.IsNullOrWhiteSpace(x)).MaximumLength(30);
    }
}

public static class RegisterClientEndpoint
{
    public static IEndpointRouteBuilder MapRegisterClientEndpoint(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/auth/register/client", async (
            RegisterClientRequest request, AuthHandler handler, CancellationToken ct) =>
        {
            var result = await handler.RegisterClientAsync(request, ct);
            if (result.IsSuccess)
                return Results.Created("/api/users/me", result.Value);
            var status = result.Error!.Code == "email_already_registered"
                ? StatusCodes.Status409Conflict
                : StatusCodes.Status422UnprocessableEntity;
            return Results.Problem(title: result.Error.Code, detail: result.Error.Message, statusCode: status);
        })
        .AllowAnonymous()
        .RequireRateLimiting("auth")
        .WithName("RegisterClient")
        .WithSummary("Register a client account")
        .WithDescription("Creates a client account with a securely hashed password and returns a JWT.")
        .Produces<AuthResponse>(StatusCodes.Status201Created)
        .ProducesProblem(StatusCodes.Status409Conflict)
        .ProducesProblem(StatusCodes.Status422UnprocessableEntity);
        return endpoints;
    }
}
