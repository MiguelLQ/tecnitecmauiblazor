using System.Data;
using Microsoft.EntityFrameworkCore;
using TekniTek.Api.Common.Persistence;
using TekniTek.Api.Common.Security;
using TekniTek.Api.Common.Storage;
using TekniTek.Api.Contracts;
using TekniTek.Api.Domain.Entities;

namespace TekniTek.Api.Features.Requests;

public sealed record RequestPhotoResponse(Guid PhotoId, string Url);

public sealed class RequestPhotoHandlers(
    AppDbContext db,
    CurrentUser currentUser,
    IFileStorageService storage)
{
    private const int MaximumPhotosPerRequest = 5;
    private const long MaximumPhotoBytes = 5 * 1024 * 1024;

    public async Task<Result<RequestPhotoResponse>> UploadAsync(
        Guid requestId,
        IFormFile? file,
        CancellationToken ct)
    {
        var image = await ValidateImageAsync(file, ct);
        if (image.Error is not null)
            return Result<RequestPhotoResponse>.Failure("validation_failed", image.Error);

        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var request = await db.ServiceRequests.SingleOrDefaultAsync(
            x => x.Id == requestId && x.ClientId == currentUser.Id, ct);
        if (request is null)
            return Result<RequestPhotoResponse>.Failure("request_not_found", "The service request was not found.");
        if (await db.RequestPhotos.CountAsync(x => x.RequestId == requestId, ct) >= MaximumPhotosPerRequest)
            return Result<RequestPhotoResponse>.Failure("photo_limit_reached", "A request can have at most five photos.");

        string? storedKey = null;
        var committed = false;
        try
        {
            await using var stream = file!.OpenReadStream();
            storedKey = await storage.SaveAsync(stream, image.Extension!, ct);
            var photo = new RequestPhoto { Id = Guid.NewGuid(), RequestId = requestId, ImageUrl = storedKey };
            db.RequestPhotos.Add(photo);
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
            committed = true;
            return Result<RequestPhotoResponse>.Success(
                new(photo.Id, $"/api/requests/{requestId}/photos/{photo.Id}"));
        }
        finally
        {
            if (!committed && storedKey is not null)
                await storage.DeleteAsync(storedKey, CancellationToken.None);
        }
    }

    public async Task<StoredMedia?> DownloadAsync(Guid requestId, Guid photoId, CancellationToken ct)
    {
        var photo = await db.RequestPhotos.AsNoTracking()
            .Where(x => x.Id == photoId && x.RequestId == requestId
                && (x.Request.ClientId == currentUser.Id || x.Request.AssignedTechnicianId == currentUser.Id))
            .Select(x => new { x.ImageUrl })
            .SingleOrDefaultAsync(ct);
        if (photo is null)
            return null;

        var contentType = Path.GetExtension(photo.ImageUrl).ToLowerInvariant() switch
        {
            ".jpg" => "image/jpeg",
            ".png" => "image/png",
            ".webp" => "image/webp",
            _ => null
        };
        if (contentType is null)
            return null;

        var content = await storage.OpenReadAsync(photo.ImageUrl, ct);
        return content is null ? null : new StoredMedia(photo.ImageUrl, content, contentType);
    }

    private static async Task<(string? Extension, string? Error)> ValidateImageAsync(IFormFile? file, CancellationToken ct)
    {
        if (file is null || file.Length == 0 || file.Length > MaximumPhotoBytes)
            return (null, "Choose an image no larger than 5 MiB.");

        var extension = file.ContentType.ToLowerInvariant() switch
        {
            "image/jpeg" => ".jpg",
            "image/png" => ".png",
            "image/webp" => ".webp",
            _ => null
        };
        if (extension is null)
            return (null, "Only JPEG, PNG and WebP images are supported.");

        await using var stream = file.OpenReadStream();
        var header = new byte[12];
        var length = await stream.ReadAsync(header.AsMemory(), ct);
        var valid = extension switch
        {
            ".jpg" => length >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF,
            ".png" => length >= 8 && header.AsSpan(0, 8).SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }),
            ".webp" => length >= 12
                && header.AsSpan(0, 4).SequenceEqual("RIFF"u8)
                && header.AsSpan(8, 4).SequenceEqual("WEBP"u8),
            _ => false
        };
        return valid ? (extension, null) : (null, "The image content does not match its declared format.");
    }
}

public static class RequestPhotoEndpoints
{
    public static RouteGroupBuilder MapRequestPhotoEndpoints(this RouteGroupBuilder group)
    {
        group.MapPost("/{requestId:guid}/photos", async (
            Guid requestId,
            IFormFile? file,
            RequestPhotoHandlers handler,
            CancellationToken ct) =>
        {
            var result = await handler.UploadAsync(requestId, file, ct);
            if (result.IsSuccess)
                return Results.Created(result.Value!.Url, result.Value);
            var statusCode = result.Error!.Code switch
            {
                "request_not_found" => StatusCodes.Status404NotFound,
                "photo_limit_reached" => StatusCodes.Status409Conflict,
                _ => StatusCodes.Status422UnprocessableEntity
            };
            return Results.Problem(title: result.Error.Code, detail: result.Error.Message, statusCode: statusCode);
        })
        .RequireAuthorization("Client")
        .WithName("UploadRequestPhoto")
        .WithSummary("Attach an image to a service request")
        .WithDescription("Stores a private JPEG, PNG or WebP image for the authenticated request owner.")
        .Accepts<IFormFile>("multipart/form-data")
        .DisableAntiforgery()
        .Produces<RequestPhotoResponse>(StatusCodes.Status201Created)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict)
        .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        group.MapGet("/{requestId:guid}/photos/{photoId:guid}", async (
            Guid requestId, Guid photoId, RequestPhotoHandlers handler, CancellationToken ct) =>
        {
            var media = await handler.DownloadAsync(requestId, photoId, ct);
            return media is null
                ? Results.NotFound()
                : Results.File(media.Content, media.ContentType, enableRangeProcessing: true);
        })
        .RequireAuthorization()
        .WithName("DownloadRequestPhoto")
        .WithSummary("Download a private service-request image")
        .WithDescription("Streams an image only to the client owner or assigned technician.")
        .Produces(StatusCodes.Status200OK)
        .Produces(StatusCodes.Status404NotFound);

        return group;
    }
}
