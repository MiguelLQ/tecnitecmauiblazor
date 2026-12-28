using FluentValidation;
using TekniTek.Api.Contracts;

namespace TekniTek.Api.Features.Auth;

public sealed class RegisterTechnicianValidator : AbstractValidator<RegisterTechnicianRequest>
{
    public RegisterTechnicianValidator()
    {
        RuleFor(x => x.FullName).NotEmpty().Must(x => !string.IsNullOrWhiteSpace(x)).MaximumLength(120);
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(160);
        RuleFor(x => x.Password).NotEmpty().MinimumLength(12).MaximumLength(256)
            .Matches("[A-Z]").WithMessage("Password must contain an uppercase letter.")
            .Matches("[a-z]").WithMessage("Password must contain a lowercase letter.")
            .Matches("[0-9]").WithMessage("Password must contain a number.")
            .Matches("[^a-zA-Z0-9]").WithMessage("Password must contain a symbol.");
        RuleFor(x => x.Phone).NotEmpty().Must(x => !string.IsNullOrWhiteSpace(x)).MaximumLength(30);
        RuleFor(x => x.Bio).NotEmpty().Must(x => !string.IsNullOrWhiteSpace(x)).MaximumLength(2000);
        RuleFor(x => x.YearsExperience).InclusiveBetween(0, 60);
        RuleFor(x => x.CoverageRadiusKm).InclusiveBetween(0.1, 500).Must(double.IsFinite);
        RuleFor(x => x.CategoryIds).Cascade(CascadeMode.Stop).NotNull().Must(x => x.Count is > 0 and <= 12)
            .WithMessage("Select between one and twelve service categories.");
        RuleFor(x => x.CategoryIds).Must(x => x!.Distinct().Count() == x.Count)
            .When(x => x.CategoryIds is not null)
            .WithMessage("Service categories must not contain duplicates.");
    }
}

public static class RegisterTechnicianEndpoint
{
    public static IEndpointRouteBuilder MapRegisterTechnicianEndpoint(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/auth/register/technician", async (
            RegisterTechnicianRequest request, AuthHandler handler, CancellationToken ct) =>
        {
            var result = await handler.RegisterTechnicianAsync(request, ct);
            if (result.IsSuccess)
                return Results.Created("/api/users/me", result.Value);
            var status = result.Error!.Code == "email_already_registered"
                ? StatusCodes.Status409Conflict
                : StatusCodes.Status422UnprocessableEntity;
            return Results.Problem(title: result.Error.Code, detail: result.Error.Message, statusCode: status);
        })
        .RequireAuthorization("Admin")
        .RequireRateLimiting("auth")
        .WithName("RegisterTechnician")
        .WithSummary("Register a technician account")
        .WithDescription("Legacy technician registration route. Only administrators may use it; prefer POST /api/admin/technicians.")
        .Produces<AuthResponse>(StatusCodes.Status201Created)
        .ProducesProblem(StatusCodes.Status409Conflict)
        .ProducesProblem(StatusCodes.Status422UnprocessableEntity);
        return endpoints;
    }
}

public static class AuthFeatureExtensions
{
    public static IServiceCollection AddAuthFeatures(this IServiceCollection services)
    {
        services.AddScoped<AuthHandler>();
        services.AddScoped<UploadAvatarHandler>();
        services.AddScoped<IValidator<LoginRequest>, LoginValidator>();
        services.AddScoped<IValidator<UpdateAccountRequest>, UpdateAccountValidator>();
        services.AddScoped<IValidator<RegisterClientRequest>, RegisterClientValidator>();
        services.AddScoped<IValidator<RegisterTechnicianRequest>, RegisterTechnicianValidator>();
        services.AddScoped<ProductionAuthHandler>();
        services.AddScoped<IValidator<PasswordResetConfirmRequest>, PasswordResetConfirmValidator>();
        return services;
    }

    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapLoginEndpoint();
        endpoints.MapGetCurrentUser();
        endpoints.MapUploadAvatar();
        endpoints.MapRegisterClientEndpoint();
        endpoints.MapRegisterTechnicianEndpoint();
        endpoints.MapProductionAuthEndpoints();
        return endpoints;
    }
}
