using FluentValidation;
using Microsoft.EntityFrameworkCore;
using TekniTek.Api.Common.Persistence;
using TekniTek.Api.Common.Security;
using TekniTek.Api.Contracts;
using TekniTek.Api.Domain.Entities;
using TekniTek.Api.Domain.Enums;

namespace TekniTek.Api.Features.Auth;

public sealed class LoginValidator : AbstractValidator<LoginRequest>
{
    public LoginValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(160);
        RuleFor(x => x.Password).NotEmpty().MaximumLength(256);
    }
}

public sealed class UpdateAccountValidator : AbstractValidator<UpdateAccountRequest>
{
    public UpdateAccountValidator()
    {
        RuleFor(x => x.FullName).NotEmpty().Must(x => !string.IsNullOrWhiteSpace(x)).MaximumLength(120);
        RuleFor(x => x.Phone).MaximumLength(30);
    }
}

public sealed class AuthHandler(
    AppDbContext db,
    PasswordHasher passwordHasher,
    JwtProvider jwtProvider,
    CurrentUser currentUser,
    IValidator<LoginRequest> loginValidator,
    IValidator<UpdateAccountRequest> accountValidator,
    IValidator<RegisterClientRequest> clientValidator,
    IValidator<RegisterTechnicianRequest> technicianValidator,
    AuthTokenService authTokens,
    IAuthEmailSender emailSender)
{
    public async Task<Result<AuthResponse>> LoginAsync(LoginRequest request, CancellationToken ct)
    {
        var validation = await loginValidator.ValidateAsync(request, ct);
        if (!validation.IsValid)
            return Invalid<AuthResponse>(validation.Errors.Select(x => x.ErrorMessage));

        var email = NormalizeEmail(request.Email);
        var user = await db.Users.SingleOrDefaultAsync(x => x.Email == email, ct);
        if (user is not null && user.LockoutUntil > DateTimeOffset.UtcNow)
            return Result<AuthResponse>.Failure("account_locked", "Too many failed attempts. Try again later.");
        if (user is null || !user.IsActive || !passwordHasher.Verify(request.Password, user.PasswordHash))
        {
            if (user is not null)
            {
                user.FailedLoginAttempts++;
                if (user.FailedLoginAttempts >= 5)
                {
                    user.LockoutUntil = DateTimeOffset.UtcNow.AddMinutes(15);
                    user.FailedLoginAttempts = 0;
                }
                await db.SaveChangesAsync(ct);
            }
            return Result<AuthResponse>.Failure("invalid_credentials", "Email or password is incorrect.");
        }

        user.FailedLoginAttempts = 0;
        user.LockoutUntil = null;
        await db.SaveChangesAsync(ct);
        authTokens.CacheUserSessionState(user.Id, user.IsActive, user.SessionsRevokedAt);

        return Result<AuthResponse>.Success(CreateResponse(user));
    }

    public async Task<AuthUserResponse?> GetCurrentAsync(CancellationToken ct)
    {
        var user = await db.Users.AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == currentUser.Id, ct);
        return user is null
            ? null
            : new AuthUserResponse(user.Id, user.FullName, user.Email, user.Role.ToString(), user.Phone, user.AvatarUrl);
    }

    public async Task<Result<AuthUserResponse>> UpdateCurrentAsync(UpdateAccountRequest request, CancellationToken ct)
    {
        var validation = await accountValidator.ValidateAsync(request, ct);
        if (!validation.IsValid)
            return Invalid<AuthUserResponse>(validation.Errors.Select(x => x.ErrorMessage));

        var user = await db.Users.SingleOrDefaultAsync(x => x.Id == currentUser.Id, ct);
        if (user is null)
            return Result<AuthUserResponse>.Failure("user_not_found", "The account was not found.");
        user.FullName = request.FullName.Trim();
        if (!string.IsNullOrWhiteSpace(request.Phone))
            user.Phone = request.Phone.Trim();
        user.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        return Result<AuthUserResponse>.Success(
            new AuthUserResponse(user.Id, user.FullName, user.Email, user.Role.ToString(), user.Phone, user.AvatarUrl));
    }

    public async Task<Result<AuthResponse>> RegisterClientAsync(RegisterClientRequest request, CancellationToken ct)
    {
        var validation = await clientValidator.ValidateAsync(request, ct);
        if (!validation.IsValid)
            return Invalid<AuthResponse>(validation.Errors.Select(x => x.ErrorMessage));

        var user = CreateUser(request.FullName, request.Email, request.Phone, UserRole.Client, request.Password);
        db.Users.Add(user);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (IsEmailConflict(ex))
        {
            return Result<AuthResponse>.Failure("email_already_registered", "An account with this email already exists.");
        }

        await SendVerificationAsync(user, ct);

        return Result<AuthResponse>.Success(CreateResponse(user));
    }

    public async Task<Result<AuthResponse>> RegisterTechnicianAsync(RegisterTechnicianRequest request, CancellationToken ct)
    {
        var validation = await technicianValidator.ValidateAsync(request, ct);
        if (!validation.IsValid)
            return Invalid<AuthResponse>(validation.Errors.Select(x => x.ErrorMessage));

        var categories = await db.ServiceCategories
            .Where(x => x.IsActive && request.CategoryIds.Contains(x.Id))
            .Select(x => x.Id)
            .ToArrayAsync(ct);
        if (categories.Length != request.CategoryIds.Distinct().Count())
            return Result<AuthResponse>.Failure("invalid_categories", "One or more selected service categories do not exist.");

        var user = CreateUser(request.FullName, request.Email, request.Phone, UserRole.Technician, request.Password);
        user.TechnicianProfile = new TechnicianProfile
        {
            UserId = user.Id,
            Bio = request.Bio.Trim(),
            YearsExperience = request.YearsExperience,
            IsAvailable = false,
            CoverageRadiusKm = (decimal)request.CoverageRadiusKm,
            BaseHourlyRate = 30m,
            IsVerified = false,
            AverageRating = 0,
            CompletedJobsCount = 0,
            UpdatedAt = DateTimeOffset.UtcNow,
            Categories = categories.Select(categoryId => new TechnicianCategory
            {
                TechnicianId = user.Id,
                CategoryId = categoryId
            }).ToList()
        };
        db.Users.Add(user);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (IsEmailConflict(ex))
        {
            return Result<AuthResponse>.Failure("email_already_registered", "An account with this email already exists.");
        }

        await SendVerificationAsync(user, ct);

        return Result<AuthResponse>.Success(CreateResponse(user));
    }

    private User CreateUser(string fullName, string email, string phone, UserRole role, string password) => new()
    {
        Id = Guid.NewGuid(),
        FullName = fullName.Trim(),
        Email = NormalizeEmail(email),
        Phone = phone.Trim(),
        PasswordHash = passwordHasher.Hash(password),
        Role = role,
        IsActive = true,
        CreatedAt = DateTimeOffset.UtcNow,
        UpdatedAt = DateTimeOffset.UtcNow
    };

    private AuthResponse CreateResponse(User user)
    {
        var token = jwtProvider.Create(user);
        return new AuthResponse(
            token.AccessToken,
            token.ExpiresAt,
            new AuthUserResponse(user.Id, user.FullName, user.Email, user.Role.ToString(), user.Phone, user.AvatarUrl));
    }

    private static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

    private static Result<T> Invalid<T>(IEnumerable<string> errors) =>
        Result<T>.Failure("validation_failed", string.Join(" ", errors));

    private static bool IsEmailConflict(DbUpdateException exception) =>
        exception.InnerException is Npgsql.PostgresException { SqlState: "23505" };

    private async Task SendVerificationAsync(User user, CancellationToken ct)
    {
        var token = await authTokens.CreateAsync(user.Id, "email_verification", TimeSpan.FromHours(24), ct);
        await emailSender.SendVerificationAsync(user.Email, token, ct);
    }
}

public static class LoginEndpoint
{
    public static IEndpointRouteBuilder MapLoginEndpoint(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/auth/login", async (LoginRequest request, AuthHandler handler, CancellationToken ct) =>
        {
            var result = await handler.LoginAsync(request, ct);
            if (result.IsSuccess)
                return Results.Ok(result.Value);
            return result.Error!.Code == "validation_failed"
                ? Results.Problem(title: result.Error.Code, detail: result.Error.Message, statusCode: StatusCodes.Status422UnprocessableEntity)
                : result.Error.Code == "account_locked"
                    ? Results.Problem(title: result.Error.Code, detail: result.Error.Message, statusCode: StatusCodes.Status423Locked)
                : Results.Problem(title: result.Error.Code, detail: result.Error.Message, statusCode: StatusCodes.Status401Unauthorized);
        })
        .AllowAnonymous()
        .RequireRateLimiting("auth")
        .WithName("Login")
        .WithSummary("Authenticate an account")
        .WithDescription("Validates credentials and returns a short-lived JWT bearer token.")
        .Produces<AuthResponse>()
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status422UnprocessableEntity);
        return endpoints;
    }
}

public static class GetCurrentUserEndpoint
{
    public static IEndpointRouteBuilder MapGetCurrentUser(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/users/me", async Task<IResult> (AuthHandler handler, CancellationToken ct) =>
        {
            var user = await handler.GetCurrentAsync(ct);
            return user is null ? Results.NotFound() : Results.Ok(user);
        })
        .RequireAuthorization()
        .WithName("GetCurrentUser")
        .WithSummary("Get the authenticated user's account")
        .WithDescription("Returns the basic account profile associated with the bearer token.")
        .Produces<AuthUserResponse>()
        .Produces(StatusCodes.Status404NotFound);

        endpoints.MapPatch("/api/users/me", async (
            UpdateAccountRequest request, AuthHandler handler, CancellationToken ct) =>
        {
            var result = await handler.UpdateCurrentAsync(request, ct);
            if (result.IsSuccess)
                return Results.Ok(result.Value);
            var statusCode = result.Error!.Code == "validation_failed"
                ? StatusCodes.Status422UnprocessableEntity
                : StatusCodes.Status404NotFound;
            return Results.Problem(title: result.Error.Code, detail: result.Error.Message, statusCode: statusCode);
        })
        .RequireAuthorization()
        .WithName("UpdateCurrentUser")
        .WithSummary("Update the authenticated user's profile settings")
        .WithDescription("Updates the account name and optional phone without allowing a role or email change.")
        .Produces<AuthUserResponse>()
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status422UnprocessableEntity);
        return endpoints;
    }
}
