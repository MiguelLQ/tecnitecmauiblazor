using Microsoft.EntityFrameworkCore;
using TekniTek.Api.Common.Persistence;
using TekniTek.Api.Common.Security;
using TekniTek.Api.Common.Storage;
using TekniTek.Api.Contracts;
using TekniTek.Api.Domain.Entities;
using TekniTek.Api.Domain.Enums;

namespace TekniTek.Api.Features.Requests;

public sealed class RequestPhotoHandlers(
    AppDbContext db,
    CurrentUser currentUser,
    IFileStorageService storage,
    ILogger<RequestPhotoHandlers> logger)
{
    private const int MaximumPhotosPerRequest = 5;

    public async Task<Result<RequestPhotoResponse>> UploadAsync(
        Guid requestId,
        IFormFile? file,
        CancellationToken ct)
    {
        var image = await ImageUploadValidator.ValidateAsync(file, ct);
        if (image.Error is not null)
            return Result<RequestPhotoResponse>.Failure("validation_failed", image.Error);

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        // Bloquea la solicitud para serializar subidas concurrentes y respetar el límite de 5 fotos.
        if (db.Database.IsNpgsql())
        {
            await db.Database.ExecuteSqlAsync(
                $"SELECT 1 FROM solicitudes_servicio WHERE id = {requestId} FOR UPDATE", ct);
        }
        var request = await db.ServiceRequests.AsNoTracking()
            .Where(x => x.Id == requestId && x.ClientId == currentUser.Id)
            .Select(x => new { x.Status })
            .SingleOrDefaultAsync(ct);
        if (request is null)
            return Result<RequestPhotoResponse>.Failure("request_not_found", "The service request was not found.");
        if (request.Status != RequestStatus.Requested)
            return Result<RequestPhotoResponse>.Failure("request_not_editable", "Photos can only be changed while the request is open.");
        if (await db.RequestPhotos.CountAsync(x => x.RequestId == requestId, ct) >= MaximumPhotosPerRequest)
            return Result<RequestPhotoResponse>.Failure("photo_limit_reached", "A request can have at most five photos.");

        string? storedKey = null;
        var committed = false;
        try
        {
            await using var stream = file!.OpenReadStream();
            storedKey = await storage.SaveAsync(stream, image.Extension!, $"teknitek/requests/{requestId:N}", ct);
            var photo = new RequestPhoto { Id = Guid.NewGuid(), RequestId = requestId, ImageUrl = storedKey };
            db.RequestPhotos.Add(photo);
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
            committed = true;
            var url = storage.GetPublicUrl(storedKey) ?? $"/api/requests/{requestId}/photos/{photo.Id}";
            return Result<RequestPhotoResponse>.Success(new(photo.Id, url));
        }
        finally
        {
            if (!committed && storedKey is not null)
                await storage.DeleteAsync(storedKey, CancellationToken.None);
        }
    }

    public async Task<Result<bool>> DeleteAsync(Guid requestId, Guid photoId, CancellationToken ct)
    {
        var photo = await db.RequestPhotos
            .Include(x => x.Request)
            .SingleOrDefaultAsync(x => x.Id == photoId && x.RequestId == requestId && x.Request.ClientId == currentUser.Id, ct);
        if (photo is null)
            return Result<bool>.Failure("photo_not_found", "The photo was not found.");
        if (photo.Request.Status != RequestStatus.Requested)
            return Result<bool>.Failure("request_not_editable", "Photos can only be changed while the request is open.");

        var key = photo.ImageUrl;
        db.RequestPhotos.Remove(photo);
        await db.SaveChangesAsync(ct);

        if (!string.IsNullOrWhiteSpace(key))
        {
            try
            {
                await storage.DeleteAsync(key, ct);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "No se pudo eliminar la foto {PhotoId} de Cloudinary.", photoId);
            }
        }

        return Result<bool>.Success(true);
    }

    public async Task<StoredMedia?> DownloadAsync(Guid requestId, Guid photoId, CancellationToken ct)
    {
        var photo = await db.RequestPhotos.AsNoTracking()
            .Where(x => x.Id == photoId && x.RequestId == requestId)
            .Select(x => new
            {
                x.ImageUrl,
                x.Request.ClientId,
                x.Request.AssignedTechnicianId,
                x.Request.Status,
                x.Request.CategoryId
            })
            .SingleOrDefaultAsync(ct);
        if (photo is null)
            return null;

        var allowed = photo.ClientId == currentUser.Id || photo.AssignedTechnicianId == currentUser.Id;
        if (!allowed && currentUser.IsInRole("Technician") && photo.Status == RequestStatus.Requested)
        {
            allowed = await db.TechnicianProfiles.AsNoTracking().AnyAsync(x =>
                x.UserId == currentUser.Id
                && x.IsAvailable
                && x.Categories.Any(category => category.CategoryId == photo.CategoryId), ct);
        }
        if (!allowed)
            return null;

        var content = await storage.OpenReadAsync(photo.ImageUrl, ct);
        if (content is null)
            return null;

        await using var buffer = new MemoryStream();
        await content.CopyToAsync(buffer, ct);
        var bytes = buffer.ToArray();
        var contentType = DetectContentType(bytes);
        return contentType is null
            ? null
            : new StoredMedia(photo.ImageUrl, new MemoryStream(bytes), contentType);
    }

    private static string? DetectContentType(byte[] bytes)
    {
        if (bytes.Length >= 3 && bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF)
            return "image/jpeg";
        if (bytes.Length >= 8 && bytes.AsSpan(0, 8).SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }))
            return "image/png";
        if (bytes.Length >= 12 && bytes.AsSpan(0, 4).SequenceEqual("RIFF"u8) && bytes.AsSpan(8, 4).SequenceEqual("WEBP"u8))
            return "image/webp";
        return null;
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
                "photo_limit_reached" or "request_not_editable" => StatusCodes.Status409Conflict,
                _ => StatusCodes.Status422UnprocessableEntity
            };
            return Results.Problem(title: result.Error.Code, detail: result.Error.Message, statusCode: statusCode);
        })
        .RequireAuthorization("Client")
        .WithName("UploadRequestPhoto")
        .WithSummary("Attach an image to a service request")
        .WithDescription("Stores a JPEG, PNG or WebP image in Cloudinary for the authenticated request owner while the request is open.")
        .Accepts<IFormFile>("multipart/form-data")
        .DisableAntiforgery()
        .Produces<RequestPhotoResponse>(StatusCodes.Status201Created)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict)
        .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        group.MapDelete("/{requestId:guid}/photos/{photoId:guid}", async (
            Guid requestId,
            Guid photoId,
            RequestPhotoHandlers handler,
            CancellationToken ct) =>
        {
            var result = await handler.DeleteAsync(requestId, photoId, ct);
            if (result.IsSuccess)
                return Results.NoContent();
            var statusCode = result.Error!.Code switch
            {
                "photo_not_found" => StatusCodes.Status404NotFound,
                "request_not_editable" => StatusCodes.Status409Conflict,
                _ => StatusCodes.Status422UnprocessableEntity
            };
            return Results.Problem(title: result.Error.Code, detail: result.Error.Message, statusCode: statusCode);
        })
        .RequireAuthorization("Client")
        .WithName("DeleteRequestPhoto")
        .WithSummary("Remove an image from a service request")
        .WithDescription("Removes the stored Cloudinary image and its record while the request is open.")
        .Produces(StatusCodes.Status204NoContent)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict);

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
