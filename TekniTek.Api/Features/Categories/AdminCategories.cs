using System.Globalization;
using System.Text;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using TekniTek.Api.Common.Persistence;
using TekniTek.Api.Common.Security;
using TekniTek.Api.Contracts;
using TekniTek.Api.Domain.Entities;
using TekniTek.Api.Features.Admin;

namespace TekniTek.Api.Features.Categories;

public sealed class CreateServiceCategoryValidator : AbstractValidator<CreateServiceCategoryRequest>
{
    public CreateServiceCategoryValidator()
    {
        RuleFor(x => x.Name).NotEmpty().Must(x => !string.IsNullOrWhiteSpace(x)).MaximumLength(100);
        RuleFor(x => x.IconName).NotEmpty().Must(x => !string.IsNullOrWhiteSpace(x)).MaximumLength(60);
        RuleFor(x => x.Slug).MaximumLength(100)
            .Must(x => string.IsNullOrWhiteSpace(x) || x.All(c => char.IsLetterOrDigit(c) || c is '-' or '_'));
        RuleFor(x => x.DisplayOrder).GreaterThanOrEqualTo(0);
    }
}

public sealed class UpdateServiceCategoryValidator : AbstractValidator<UpdateServiceCategoryRequest>
{
    public UpdateServiceCategoryValidator()
    {
        RuleFor(x => x.Name).NotEmpty().Must(x => !string.IsNullOrWhiteSpace(x)).MaximumLength(100);
        RuleFor(x => x.IconName).NotEmpty().Must(x => !string.IsNullOrWhiteSpace(x)).MaximumLength(60);
        RuleFor(x => x.Slug).MaximumLength(100)
            .Must(x => string.IsNullOrWhiteSpace(x) || x.All(c => char.IsLetterOrDigit(c) || c is '-' or '_'));
        RuleFor(x => x.DisplayOrder).GreaterThanOrEqualTo(0);
    }
}

public sealed class AdminCategoriesHandler(
    AppDbContext db,
    IValidator<CreateServiceCategoryRequest> createValidator,
    IValidator<UpdateServiceCategoryRequest> updateValidator,
    AdminAuditService audit)
{
    public async Task<IReadOnlyList<AdminCategoryResponse>> ListAsync(CancellationToken ct) =>
        await db.ServiceCategories.AsNoTracking()
            .OrderBy(x => x.DisplayOrder)
            .ThenBy(x => x.Name)
            .Select(x => new AdminCategoryResponse(
                x.Id, x.Name, x.IconName, x.Slug, x.DisplayOrder, x.IsActive, x.Technicians.Count))
            .ToListAsync(ct);

    public Task<AdminCategoryResponse?> GetAsync(int categoryId, CancellationToken ct) =>
        db.ServiceCategories.AsNoTracking()
            .Where(x => x.Id == categoryId)
            .Select(x => new AdminCategoryResponse(
                x.Id, x.Name, x.IconName, x.Slug, x.DisplayOrder, x.IsActive, x.Technicians.Count))
            .SingleOrDefaultAsync(ct);

    public async Task<Result<AdminCategoryResponse>> CreateAsync(
        CreateServiceCategoryRequest request, CancellationToken ct)
    {
        var validation = await createValidator.ValidateAsync(request, ct);
        if (!validation.IsValid)
            return Invalid<AdminCategoryResponse>(validation.Errors.Select(x => x.ErrorMessage));

        var slug = NormalizeSlug(request.Slug, request.Name);
        if (await db.ServiceCategories.AnyAsync(x => x.Slug == slug, ct))
            return Result<AdminCategoryResponse>.Failure("slug_already_exists", "Another category already uses this slug.");

        var category = new ServiceCategory
        {
            Name = request.Name.Trim(),
            IconName = request.IconName.Trim(),
            Slug = slug,
            DisplayOrder = request.DisplayOrder,
            IsActive = true
        };
        db.ServiceCategories.Add(category);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (IsUniqueConflict(ex))
        {
            return Result<AdminCategoryResponse>.Failure("slug_already_exists", "Another category already uses this slug.");
        }

        audit.Add("create", "category", category.Id.ToString(), new { category.Name, category.Slug });
        await db.SaveChangesAsync(ct);

        return Result<AdminCategoryResponse>.Success(ToResponse(category, 0));
    }

    public async Task<Result<AdminCategoryResponse>> UpdateAsync(
        int categoryId, UpdateServiceCategoryRequest request, CancellationToken ct)
    {
        var validation = await updateValidator.ValidateAsync(request, ct);
        if (!validation.IsValid)
            return Invalid<AdminCategoryResponse>(validation.Errors.Select(x => x.ErrorMessage));

        var category = await db.ServiceCategories
            .SingleOrDefaultAsync(x => x.Id == categoryId, ct);
        if (category is null)
            return Result<AdminCategoryResponse>.Failure("category_not_found", "The service category was not found.");

        var slug = NormalizeSlug(request.Slug, request.Name);
        if (await db.ServiceCategories.AnyAsync(x => x.Id != categoryId && x.Slug == slug, ct))
            return Result<AdminCategoryResponse>.Failure("slug_already_exists", "Another category already uses this slug.");

        category.Name = request.Name.Trim();
        category.IconName = request.IconName.Trim();
        category.Slug = slug;
        category.DisplayOrder = request.DisplayOrder;
        category.IsActive = request.IsActive;
        audit.Add("update", "category", category.Id.ToString(), new { category.Name, category.Slug, category.IsActive });
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (IsUniqueConflict(ex))
        {
            return Result<AdminCategoryResponse>.Failure("slug_already_exists", "Another category already uses this slug.");
        }

        return Result<AdminCategoryResponse>.Success(ToResponse(category, await db.TechnicianCategories.CountAsync(x => x.CategoryId == categoryId, ct)));
    }

    public async Task<bool> HideAsync(int categoryId, CancellationToken ct)
    {
        var category = await db.ServiceCategories.SingleOrDefaultAsync(x => x.Id == categoryId, ct);
        if (category is null)
            return false;
        category.IsActive = false;
        audit.Add("hide", "category", category.Id.ToString());
        await db.SaveChangesAsync(ct);
        return true;
    }

    private static AdminCategoryResponse ToResponse(ServiceCategory category, int technicianCount) =>
        new(category.Id, category.Name, category.IconName, category.Slug,
            category.DisplayOrder, category.IsActive, technicianCount);

    private static string NormalizeSlug(string? value, string name)
    {
        var source = string.IsNullOrWhiteSpace(value) ? name : value;
        var normalized = source.Trim().Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder();
        foreach (var character in normalized)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) == UnicodeCategory.NonSpacingMark)
                continue;
            builder.Append(char.IsLetterOrDigit(character) ? char.ToLowerInvariant(character) : '-');
        }
        return string.Join('-', builder.ToString().Split('-', StringSplitOptions.RemoveEmptyEntries));
    }

    private static Result<T> Invalid<T>(IEnumerable<string> errors) =>
        Result<T>.Failure("validation_failed", string.Join(" ", errors));

    private static bool IsUniqueConflict(DbUpdateException exception) =>
        exception.InnerException is PostgresException { SqlState: "23505" };
}

public static class AdminCategoryEndpoints
{
    public static IEndpointRouteBuilder MapAdminCategoryEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/admin/categories").RequireAuthorization("Admin");

        group.MapGet("", async (AdminCategoriesHandler handler, CancellationToken ct) =>
                TypedResults.Ok(await handler.ListAsync(ct)))
            .WithName("AdminListCategories")
            .WithSummary("List all service categories")
            .Produces<IReadOnlyList<AdminCategoryResponse>>();

        group.MapPost("", async Task<IResult> (
            CreateServiceCategoryRequest request, AdminCategoriesHandler handler, CancellationToken ct) =>
        {
            var result = await handler.CreateAsync(request, ct);
            return result.IsSuccess
                ? TypedResults.Created($"/api/admin/categories/{result.Value!.Id}", result.Value)
                : ToProblem(result);
        })
            .WithName("AdminCreateCategory")
            .WithSummary("Create a service category")
            .Produces<AdminCategoryResponse>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        group.MapGet("/{categoryId:int}", async Task<IResult> (
            int categoryId, AdminCategoriesHandler handler, CancellationToken ct) =>
        {
            var result = await handler.GetAsync(categoryId, ct);
            return result is null ? TypedResults.NotFound() : TypedResults.Ok(result);
        })
            .WithName("AdminGetCategory")
            .WithSummary("Get a service category")
            .Produces<AdminCategoryResponse>()
            .Produces(StatusCodes.Status404NotFound);

        group.MapPut("/{categoryId:int}", async Task<IResult> (
            int categoryId, UpdateServiceCategoryRequest request, AdminCategoriesHandler handler, CancellationToken ct) =>
        {
            var result = await handler.UpdateAsync(categoryId, request, ct);
            return result.IsSuccess ? TypedResults.Ok(result.Value) : ToProblem(result);
        })
            .WithName("AdminUpdateCategory")
            .WithSummary("Update a service category")
            .Produces<AdminCategoryResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        group.MapDelete("/{categoryId:int}", async Task<IResult> (
            int categoryId, AdminCategoriesHandler handler, CancellationToken ct) =>
            await handler.HideAsync(categoryId, ct)
                ? TypedResults.NoContent()
                : TypedResults.NotFound())
            .WithName("AdminHideCategory")
            .WithSummary("Hide a service category without deleting history")
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status404NotFound);

        return endpoints;
    }

    private static IResult ToProblem(Result<AdminCategoryResponse> result)
    {
        var status = result.Error!.Code switch
        {
            "category_not_found" => StatusCodes.Status404NotFound,
            "slug_already_exists" => StatusCodes.Status409Conflict,
            "validation_failed" => StatusCodes.Status422UnprocessableEntity,
            _ => StatusCodes.Status400BadRequest
        };
        return Results.Problem(title: result.Error.Code, detail: result.Error.Message, statusCode: status);
    }
}
