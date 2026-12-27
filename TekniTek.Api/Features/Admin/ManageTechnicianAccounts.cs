using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using TekniTek.Api.Common.Persistence;
using TekniTek.Api.Common.Security;
using TekniTek.Api.Contracts;
using TekniTek.Api.Domain.Entities;
using TekniTek.Api.Domain.Enums;

namespace TekniTek.Api.Features.Admin;

public sealed class AdminCreateTechnicianValidator : AbstractValidator<AdminCreateTechnicianRequest>
{
    public AdminCreateTechnicianValidator()
    {
        RuleFor(x => x.FullName).NotEmpty().Must(x => !string.IsNullOrWhiteSpace(x)).MaximumLength(120);
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(160);
        RuleFor(x => x.Password).NotEmpty().MinimumLength(12).MaximumLength(256)
            .Matches("[A-Z]").Matches("[a-z]").Matches("[0-9]").Matches("[^a-zA-Z0-9]");
        RuleFor(x => x.Phone).NotEmpty().Must(x => !string.IsNullOrWhiteSpace(x)).MaximumLength(30);
        RuleFor(x => x.Bio).NotEmpty().Must(x => !string.IsNullOrWhiteSpace(x)).MaximumLength(2000);
        RuleFor(x => x.YearsExperience).InclusiveBetween(0, 60);
        RuleFor(x => x.CoverageRadiusKm).InclusiveBetween(0.1, 500).Must(double.IsFinite);
        RuleFor(x => x.CategoryIds).Cascade(CascadeMode.Stop).NotNull().Must(x => x.Count is > 0 and <= 12);
        RuleFor(x => x.CategoryIds).Must(x => x!.Distinct().Count() == x.Count)
            .When(x => x.CategoryIds is not null);
    }
}

public sealed class AdminUpdateTechnicianValidator : AbstractValidator<AdminUpdateTechnicianRequest>
{
    public AdminUpdateTechnicianValidator()
    {
        RuleFor(x => x.FullName).NotEmpty().Must(x => !string.IsNullOrWhiteSpace(x)).MaximumLength(120);
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(160);
        RuleFor(x => x.Phone).NotEmpty().Must(x => !string.IsNullOrWhiteSpace(x)).MaximumLength(30);
        RuleFor(x => x.Bio).NotEmpty().Must(x => !string.IsNullOrWhiteSpace(x)).MaximumLength(2000);
        RuleFor(x => x.YearsExperience).InclusiveBetween(0, 60);
        RuleFor(x => x.CoverageRadiusKm).InclusiveBetween(0.1, 500).Must(double.IsFinite);
        RuleFor(x => x.CategoryIds).Cascade(CascadeMode.Stop).NotNull().Must(x => x.Count is > 0 and <= 12);
        RuleFor(x => x.CategoryIds).Must(x => x!.Distinct().Count() == x.Count)
            .When(x => x.CategoryIds is not null);
    }
}

public sealed class AdminTechnicianAccountHandler(
    AppDbContext db,
    PasswordHasher passwordHasher,
    IValidator<AdminCreateTechnicianRequest> createValidator,
    IValidator<AdminUpdateTechnicianRequest> updateValidator,
    AdminAuditService audit,
    AdminTechnicianHandler technicianHandler)
{
    public async Task<Result<AdminTechnicianDetail>> CreateAsync(
        AdminCreateTechnicianRequest request, CancellationToken ct)
    {
        var validation = await createValidator.ValidateAsync(request, ct);
        if (!validation.IsValid)
            return Invalid(validation.Errors.Select(x => x.ErrorMessage));

        var email = NormalizeEmail(request.Email);
        if (await db.Users.AnyAsync(x => x.Email == email, ct))
            return Result<AdminTechnicianDetail>.Failure("email_already_registered", "An account with this email already exists.");

        var categoryIds = await ActiveCategoryIdsAsync(request.CategoryIds, ct);
        if (categoryIds.Length != request.CategoryIds.Distinct().Count())
            return Result<AdminTechnicianDetail>.Failure("invalid_categories", "One or more selected service categories do not exist or are hidden.");

        var now = DateTimeOffset.UtcNow;
        var userId = Guid.NewGuid();
        var user = new User
        {
            Id = userId, FullName = request.FullName.Trim(), Email = email,
            PasswordHash = passwordHasher.Hash(request.Password), Phone = request.Phone.Trim(),
            Role = UserRole.Technician, IsActive = request.IsActive, CreatedAt = now, UpdatedAt = now,
            TechnicianProfile = CreateProfile(userId, request, categoryIds, now)
        };
        db.Users.Add(user);
        audit.Add("create", "technician", user.Id.ToString(), new { user.IsActive, user.TechnicianProfile!.IsVerified, categoryCount = categoryIds.Length });

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (IsEmailConflict(ex))
        {
            return Result<AdminTechnicianDetail>.Failure("email_already_registered", "An account with this email already exists.");
        }

        return Result<AdminTechnicianDetail>.Success((await technicianHandler.GetAsync(user.Id, ct))!);
    }

    public async Task<Result<AdminTechnicianDetail>> UpdateAsync(
        Guid technicianId, AdminUpdateTechnicianRequest request, CancellationToken ct)
    {
        var validation = await updateValidator.ValidateAsync(request, ct);
        if (!validation.IsValid)
            return Invalid(validation.Errors.Select(x => x.ErrorMessage));

        var profile = await db.TechnicianProfiles.Include(x => x.User).Include(x => x.Categories)
            .SingleOrDefaultAsync(x => x.UserId == technicianId && x.User.Role == UserRole.Technician, ct);
        if (profile is null)
            return Result<AdminTechnicianDetail>.Failure("technician_not_found", "The technician account was not found.");

        var email = NormalizeEmail(request.Email);
        if (await db.Users.AnyAsync(x => x.Id != technicianId && x.Email == email, ct))
            return Result<AdminTechnicianDetail>.Failure("email_already_registered", "An account with this email already exists.");

        var categoryIds = await ActiveCategoryIdsAsync(request.CategoryIds, ct);
        if (categoryIds.Length != request.CategoryIds.Distinct().Count())
            return Result<AdminTechnicianDetail>.Failure("invalid_categories", "One or more selected service categories do not exist or are hidden.");

        profile.User.FullName = request.FullName.Trim();
        profile.User.Email = email;
        profile.User.Phone = request.Phone.Trim();
        profile.User.UpdatedAt = DateTimeOffset.UtcNow;
        profile.Bio = request.Bio.Trim();
        profile.YearsExperience = request.YearsExperience;
        profile.CoverageRadiusKm = (decimal)request.CoverageRadiusKm;
        profile.UpdatedAt = DateTimeOffset.UtcNow;
        profile.Categories.Clear();
        foreach (var categoryId in categoryIds)
        {
            profile.Categories.Add(new TechnicianCategory { TechnicianId = technicianId, CategoryId = categoryId });
        }
        audit.Add("update", "technician", technicianId.ToString(), new { categoryCount = categoryIds.Length });

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (IsEmailConflict(ex))
        {
            return Result<AdminTechnicianDetail>.Failure("email_already_registered", "An account with this email already exists.");
        }

        return Result<AdminTechnicianDetail>.Success((await technicianHandler.GetAsync(technicianId, ct))!);
    }

    private async Task<int[]> ActiveCategoryIdsAsync(IReadOnlyList<int> requested, CancellationToken ct) =>
        await db.ServiceCategories.Where(x => x.IsActive && requested.Contains(x.Id))
            .Select(x => x.Id).ToArrayAsync(ct);

    private static TechnicianProfile CreateProfile(Guid technicianId, AdminCreateTechnicianRequest request, int[] categoryIds, DateTimeOffset now) => new()
    {
        Bio = request.Bio.Trim(), YearsExperience = request.YearsExperience,
        IsAvailable = false, IsVerified = request.IsVerified,
        CoverageRadiusKm = (decimal)request.CoverageRadiusKm, BaseHourlyRate = 30m,
        AverageRating = 0, CompletedJobsCount = 0, UpdatedAt = now,
        Categories = categoryIds.Select(categoryId => new TechnicianCategory { TechnicianId = technicianId, CategoryId = categoryId }).ToList()
    };

    private static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();
    private static Result<AdminTechnicianDetail> Invalid(IEnumerable<string> errors) =>
        Result<AdminTechnicianDetail>.Failure("validation_failed", string.Join(" ", errors));
    private static bool IsEmailConflict(DbUpdateException exception) =>
        exception.InnerException is PostgresException { SqlState: "23505" };
}

public static class AdminTechnicianAccountEndpoints
{
    public static IEndpointRouteBuilder MapAdminCreateTechnicianEndpoint(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/admin/technicians").RequireAuthorization("Admin");

        group.MapPost("", async Task<IResult> (
            AdminCreateTechnicianRequest request, AdminTechnicianAccountHandler handler, CancellationToken ct) =>
        {
            var result = await handler.CreateAsync(request, ct);
            return result.IsSuccess ? TypedResults.Created($"/api/admin/technicians/{result.Value!.Id}", result.Value) : Problem(result);
        })
            .WithName("AdminCreateTechnician")
            .WithSummary("Create a technician account")
            .Produces<AdminTechnicianDetail>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        group.MapPut("/{technicianId:guid}", async Task<IResult> (
            Guid technicianId, AdminUpdateTechnicianRequest request, AdminTechnicianAccountHandler handler, CancellationToken ct) =>
        {
            var result = await handler.UpdateAsync(technicianId, request, ct);
            return result.IsSuccess ? TypedResults.Ok(result.Value) : Problem(result);
        })
            .WithName("AdminUpdateTechnician")
            .WithSummary("Edit a technician account and profile")
            .Produces<AdminTechnicianDetail>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        return endpoints;
    }

    private static IResult Problem(Result<AdminTechnicianDetail> result)
    {
        var status = result.Error!.Code switch
        {
            "technician_not_found" => StatusCodes.Status404NotFound,
            "email_already_registered" => StatusCodes.Status409Conflict,
            "validation_failed" or "invalid_categories" => StatusCodes.Status422UnprocessableEntity,
            _ => StatusCodes.Status400BadRequest
        };
        return Results.Problem(title: result.Error.Code, detail: result.Error.Message, statusCode: status);
    }
}
