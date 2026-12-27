using FluentValidation;
using Microsoft.EntityFrameworkCore;
using TekniTek.Api.Common.Persistence;
using TekniTek.Api.Common.Security;
using TekniTek.Api.Contracts;
using TekniTek.Api.Domain.Entities;
using TekniTek.Api.Domain.Enums;

namespace TekniTek.Api.Features.Technicians;

/// <summary>Canonical technician availability days stored in PostgreSQL.</summary>
internal static class TechnicianAvailabilityDays
{
    public static bool TryNormalize(string? value, out string canonical)
    {
        switch (value?.Trim().ToLowerInvariant())
        {
            case "lun": canonical = "Lun"; return true;
            case "mar": canonical = "Mar"; return true;
            case "mie" or "mié": canonical = "Mie"; return true;
            case "jue": canonical = "Jue"; return true;
            case "vie": canonical = "Vie"; return true;
            case "sab" or "sáb": canonical = "Sab"; return true;
            case "dom": canonical = "Dom"; return true;
            default: canonical = string.Empty; return false;
        }
    }
}

public sealed class UpdateTechnicianProfileValidator : AbstractValidator<UpdateTechnicianProfileRequest>
{
    public UpdateTechnicianProfileValidator()
    {
        RuleFor(x => x.FullName).NotEmpty().Must(x => !string.IsNullOrWhiteSpace(x)).MaximumLength(120);
        RuleFor(x => x.Phone).NotEmpty().Must(x => !string.IsNullOrWhiteSpace(x)).MaximumLength(30);
        RuleFor(x => x.AvatarUrl).MaximumLength(500)
            .Must(x => string.IsNullOrWhiteSpace(x) || Uri.TryCreate(x, UriKind.Absolute, out _))
            .WithMessage("AvatarUrl must be an absolute URL.");
        RuleFor(x => x.Headline).MaximumLength(140);
        RuleFor(x => x.Bio).MaximumLength(2000);
        RuleFor(x => x.YearsExperience).InclusiveBetween(0, 60);
        RuleFor(x => x.BaseHourlyRate).InclusiveBetween(0m, 100000m);
        RuleFor(x => x.CoverageRadiusKm).InclusiveBetween(0.5m, 100m);
        RuleFor(x => x.AvailableShift).IsInEnum();
        RuleFor(x => x.AvailableDays).Cascade(CascadeMode.Stop).NotNull()
            .Must(x => x.Count is > 0 and <= 7)
            .WithMessage("Select between one and seven availability days.");
        RuleFor(x => x.AvailableDays).Must(x => x!.All(day => TechnicianAvailabilityDays.TryNormalize(day, out _)))
            .When(x => x.AvailableDays is not null)
            .WithMessage("Availability days must be Lun, Mar, Mie, Jue, Vie, Sab or Dom.");
        RuleFor(x => x.CategoryIds).Cascade(CascadeMode.Stop).NotNull()
            .Must(x => x.Count is > 0 and <= 12)
            .WithMessage("Select between one and twelve service categories.");
        RuleFor(x => x.CategoryIds).Must(x => x!.Distinct().Count() == x.Count)
            .When(x => x.CategoryIds is not null)
            .WithMessage("Service categories must not contain duplicates.");
    }
}

public sealed class GetMyTechnicianProfileHandler(AppDbContext db, CurrentUser currentUser)
{
    public async Task<MyTechnicianProfileResponse?> HandleAsync(CancellationToken ct) =>
        await db.Users.AsNoTracking()
            .Where(x => x.Id == currentUser.Id && x.TechnicianProfile != null)
            .Select(x => new MyTechnicianProfileResponse(
                x.Id,
                x.FullName,
                x.Email,
                x.Phone,
                x.AvatarUrl,
                x.TechnicianProfile!.Headline,
                x.TechnicianProfile.Bio,
                x.TechnicianProfile.YearsExperience,
                x.TechnicianProfile.BaseHourlyRate,
                x.TechnicianProfile.CoverageRadiusKm,
                x.TechnicianProfile.AvailableDays,
                x.TechnicianProfile.AvailableShift,
                x.TechnicianProfile.IsAvailable,
                x.TechnicianProfile.Categories
                    .OrderBy(category => category.Category.Name)
                    .Select(category => new ServiceCategoryResponse(
                        category.Category.Id,
                        category.Category.Name,
                        category.Category.IconName,
                        category.Category.Slug))
                    .ToList()))
            .SingleOrDefaultAsync(ct);
}

public sealed class UpdateTechnicianProfileHandler(
    AppDbContext db,
    CurrentUser currentUser,
    GetMyTechnicianProfileHandler getHandler,
    IValidator<UpdateTechnicianProfileRequest> validator)
{
    public async Task<Result<MyTechnicianProfileResponse>> HandleAsync(
        UpdateTechnicianProfileRequest request,
        CancellationToken ct)
    {
        var validation = await validator.ValidateAsync(request, ct);
        if (!validation.IsValid)
            return Result<MyTechnicianProfileResponse>.Failure(
                "validation_failed",
                string.Join(" ", validation.Errors.Select(x => x.ErrorMessage)));

        var user = await db.Users
            .Include(x => x.TechnicianProfile)
            .ThenInclude(x => x!.Categories)
            .SingleOrDefaultAsync(x => x.Id == currentUser.Id, ct);
        if (user?.TechnicianProfile is null)
            return Result<MyTechnicianProfileResponse>.Failure(
                "technician_not_found",
                "The technician profile was not found.");

        var categoryIds = request.CategoryIds.Distinct().ToArray();
        var existingCategoryIds = await db.ServiceCategories
            .Where(x => x.IsActive && categoryIds.Contains(x.Id))
            .Select(x => x.Id)
            .ToArrayAsync(ct);
        if (existingCategoryIds.Length != categoryIds.Length)
            return Result<MyTechnicianProfileResponse>.Failure(
                "invalid_categories",
                "One or more selected service categories do not exist.");

        var now = DateTimeOffset.UtcNow;
        user.FullName = request.FullName.Trim();
        user.Phone = request.Phone.Trim();
        user.AvatarUrl = string.IsNullOrWhiteSpace(request.AvatarUrl) ? null : request.AvatarUrl.Trim();
        user.UpdatedAt = now;

        var profile = user.TechnicianProfile;
        profile.Headline = string.IsNullOrWhiteSpace(request.Headline) ? null : request.Headline.Trim();
        profile.Bio = string.IsNullOrWhiteSpace(request.Bio) ? null : request.Bio.Trim();
        profile.YearsExperience = request.YearsExperience;
        profile.BaseHourlyRate = request.BaseHourlyRate;
        profile.CoverageRadiusKm = request.CoverageRadiusKm;
        profile.AvailableDays = request.AvailableDays
            .Select(day => TechnicianAvailabilityDays.TryNormalize(day, out var normalized) ? normalized : day.Trim())
            .Distinct()
            .ToArray();
        profile.AvailableShift = request.AvailableShift;
        profile.UpdatedAt = now;

        foreach (var category in profile.Categories.Where(x => !categoryIds.Contains(x.CategoryId)).ToList())
            db.TechnicianCategories.Remove(category);

        foreach (var categoryId in categoryIds.Where(id => profile.Categories.All(x => x.CategoryId != id)))
        {
            profile.Categories.Add(new TechnicianCategory
            {
                TechnicianId = user.Id,
                CategoryId = categoryId
            });
        }

        await db.SaveChangesAsync(ct);

        var updated = await getHandler.HandleAsync(ct);
        return Result<MyTechnicianProfileResponse>.Success(updated!);
    }
}

public static class MyTechnicianProfileEndpoint
{
    public static IEndpointRouteBuilder MapGetMyTechnicianProfile(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/technician/profile", async Task<IResult> (
            GetMyTechnicianProfileHandler handler, CancellationToken ct) =>
        {
            var profile = await handler.HandleAsync(ct);
            return profile is null ? TypedResults.NotFound() : TypedResults.Ok(profile);
        })
        .RequireAuthorization("Technician")
        .WithName("GetMyTechnicianProfile")
        .WithSummary("Get the authenticated technician's editable profile")
        .WithDescription("Returns account, professional settings and service categories of the authenticated technician.")
        .Produces<MyTechnicianProfileResponse>()
        .Produces(StatusCodes.Status404NotFound);
        return endpoints;
    }

    public static IEndpointRouteBuilder MapUpdateMyTechnicianProfile(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPut("/api/technician/profile", async Task<IResult> (
            UpdateTechnicianProfileRequest request, UpdateTechnicianProfileHandler handler, CancellationToken ct) =>
        {
            var result = await handler.HandleAsync(request, ct);
            if (result.IsSuccess)
                return Results.Ok(result.Value);
            var status = result.Error!.Code == "technician_not_found"
                ? StatusCodes.Status404NotFound
                : StatusCodes.Status422UnprocessableEntity;
            return Results.Problem(title: result.Error.Code, detail: result.Error.Message, statusCode: status);
        })
        .RequireAuthorization("Technician")
        .WithName("UpdateMyTechnicianProfile")
        .WithSummary("Update the authenticated technician's profile")
        .WithDescription("Updates account name/phone/avatar plus bio, headline, rates, coverage, availability days/shift and service categories.")
        .Produces<MyTechnicianProfileResponse>()
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status422UnprocessableEntity);
        return endpoints;
    }
}
