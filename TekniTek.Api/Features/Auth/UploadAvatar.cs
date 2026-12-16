using Microsoft.EntityFrameworkCore;
using TekniTek.Api.Common.Persistence;
using TekniTek.Api.Common.Security;
using TekniTek.Api.Common.Storage;
using TekniTek.Api.Contracts;

namespace TekniTek.Api.Features.Auth;

public sealed class UploadAvatarHandler(
    AppDbContext db,
    CurrentUser currentUser,
    IFileStorageService storage,
    ILogger<UploadAvatarHandler> logger)
{
    public async Task<Result<AuthUserResponse>> HandleAsync(IFormFile? file, CancellationToken ct)
    {
        var image = await ImageUploadValidator.ValidateAsync(file, ct);
        if (image.Error is not null)
            return Result<AuthUserResponse>.Failure("validation_failed", image.Error);

        var user = await db.Users.SingleOrDefaultAsync(x => x.Id == currentUser.Id, ct);
        if (user is null)
            return Result<AuthUserResponse>.Failure("user_not_found", "The account was not found.");

        var previousUrl = user.AvatarUrl;
        string? storedKey = null;
        var committed = false;
        try
        {
            await using var stream = file!.OpenReadStream();
            storedKey = await storage.SaveAsync(stream, image.Extension!, $"teknitek/avatars/{user.Id:N}", ct);
            var url = storage.GetPublicUrl(storedKey, squareSize: 400);
            if (url is null)
                return Result<AuthUserResponse>.Failure("storage_unavailable", "Cloudinary storage is not configured.");

            user.AvatarUrl = url;
            user.UpdatedAt = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync(ct);
            committed = true;
        }
        finally
        {
            if (!committed && storedKey is not null)
            {
                try
                {
                    await storage.DeleteAsync(storedKey, CancellationToken.None);
                }
                catch (Exception ex)
                {
                    logger.LogWarning(ex, "No se pudo limpiar el avatar fallido de Cloudinary.");
                }
            }
        }

        var previousKey = storage.TryGetPublicIdFromUrl(previousUrl);
        if (previousKey is not null && !string.Equals(previousKey, storedKey, StringComparison.Ordinal))
        {
            try
            {
                await storage.DeleteAsync(previousKey, CancellationToken.None);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "No se pudo eliminar el avatar anterior de Cloudinary.");
            }
        }

        return Result<AuthUserResponse>.Success(new AuthUserResponse(
            user.Id,
            user.FullName,
            user.Email,
            user.Role.ToString(),
            user.Phone,
            user.AvatarUrl));
    }
}

public static class UploadAvatarEndpoint
{
    public static IEndpointRouteBuilder MapUploadAvatar(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/users/me/avatar", async Task<IResult> (
            IFormFile? file,
            UploadAvatarHandler handler,
            CancellationToken ct) =>
        {
            var result = await handler.HandleAsync(file, ct);
            if (result.IsSuccess)
                return Results.Ok(result.Value);
            var statusCode = result.Error!.Code switch
            {
                "user_not_found" => StatusCodes.Status404NotFound,
                "storage_unavailable" => StatusCodes.Status503ServiceUnavailable,
                _ => StatusCodes.Status422UnprocessableEntity
            };
            return Results.Problem(title: result.Error.Code, detail: result.Error.Message, statusCode: statusCode);
        })
        .RequireAuthorization()
        .WithName("UploadAvatar")
        .WithSummary("Upload the authenticated user's profile photo")
        .WithDescription("Stores a JPEG, PNG or WebP avatar in Cloudinary and updates the account profile photo.")
        .Accepts<IFormFile>("multipart/form-data")
        .DisableAntiforgery()
        .Produces<AuthUserResponse>()
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
        .ProducesProblem(StatusCodes.Status503ServiceUnavailable);
        return endpoints;
    }
}
