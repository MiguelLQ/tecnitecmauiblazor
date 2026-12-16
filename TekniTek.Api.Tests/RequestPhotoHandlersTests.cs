using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using TekniTek.Api.Domain.Entities;
using TekniTek.Api.Domain.Enums;
using TekniTek.Api.Features.Requests;
using Xunit;

namespace TekniTek.Api.Tests;

/// <summary>Subida, límite, borrado y descarga protegida de fotos de solicitud.</summary>
public sealed class RequestPhotoHandlersTests
{
    [Fact]
    public async Task OwnerUploadsPhotoAndGetsStoredUrl()
    {
        using var db = TestSupport.CreateDb();
        var ownerId = Guid.NewGuid();
        var request = TestSupport.AddRequest(db, ownerId);
        await db.SaveChangesAsync();
        var storage = new FakeStorage();
        var handler = new RequestPhotoHandlers(db, TestSupport.User(ownerId, "Client"), storage, NullLogger<RequestPhotoHandlers>.Instance);

        var result = await handler.UploadAsync(
            request.Id,
            TestSupport.FormFile(TestSupport.Png(), "image/png"),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        var photo = await db.RequestPhotos.SingleAsync();
        Assert.Equal(photo.Id, result.Value!.PhotoId);
        Assert.Equal($"https://res.cloudinary.test/{photo.ImageUrl}", result.Value.Url);
        Assert.StartsWith($"teknitek/requests/{request.Id:N}/", photo.ImageUrl);
    }

    [Fact]
    public async Task UploadRejectsInvalidImageForeignRequestClosedRequestAndLimit()
    {
        using var db = TestSupport.CreateDb();
        var ownerId = Guid.NewGuid();
        var request = TestSupport.AddRequest(db, ownerId);
        var closed = TestSupport.AddRequest(db, ownerId, RequestStatus.Accepted);
        var full = TestSupport.AddRequest(db, ownerId);
        for (var i = 0; i < 5; i++)
            TestSupport.AddPhoto(db, full.Id, $"teknitek/requests/{full.Id:N}/foto{i}.jpg");
        await db.SaveChangesAsync();
        var storage = new FakeStorage();
        var handler = new RequestPhotoHandlers(db, TestSupport.User(ownerId, "Client"), storage, NullLogger<RequestPhotoHandlers>.Instance);

        var invalid = await handler.UploadAsync(request.Id,
            TestSupport.FormFile([1, 2, 3], "image/png", "bad.png"),
            CancellationToken.None);
        var foreign = await handler.UploadAsync(Guid.NewGuid(), TestSupport.FormFile(TestSupport.Png(), "image/png"), CancellationToken.None);
        var notEditable = await handler.UploadAsync(closed.Id, TestSupport.FormFile(TestSupport.Png(), "image/png"), CancellationToken.None);
        var limit = await handler.UploadAsync(full.Id, TestSupport.FormFile(TestSupport.Png(), "image/png"), CancellationToken.None);

        Assert.Equal("validation_failed", invalid.Error!.Code);
        Assert.Equal("request_not_found", foreign.Error!.Code);
        Assert.Equal("request_not_editable", notEditable.Error!.Code);
        Assert.Equal("photo_limit_reached", limit.Error!.Code);
        Assert.Empty(storage.Files);
    }

    [Fact]
    public async Task DeleteRemovesRecordAndCloudAssetAndSurvivesStorageFailure()
    {
        using var db = TestSupport.CreateDb();
        var ownerId = Guid.NewGuid();
        var request = TestSupport.AddRequest(db, ownerId);
        var first = TestSupport.AddPhoto(db, request.Id, "key-1");
        var second = TestSupport.AddPhoto(db, request.Id, "key-2");
        await db.SaveChangesAsync();
        var storage = new FakeStorage { ThrowOnDeleteKeys = { "key-2" } };
        var handler = new RequestPhotoHandlers(db, TestSupport.User(ownerId, "Client"), storage, NullLogger<RequestPhotoHandlers>.Instance);

        var deleted = await handler.DeleteAsync(request.Id, first.Id, CancellationToken.None);
        var survived = await handler.DeleteAsync(request.Id, second.Id, CancellationToken.None);

        Assert.True(deleted.IsSuccess);
        Assert.True(survived.IsSuccess);
        Assert.Equal(["key-1", "key-2"], storage.DeletedKeys);
        Assert.Empty(await db.RequestPhotos.ToListAsync());
    }

    [Fact]
    public async Task DeleteRejectsForeignPhotoClosedRequestAndMissingPhoto()
    {
        using var db = TestSupport.CreateDb();
        var ownerId = Guid.NewGuid();
        var request = TestSupport.AddRequest(db, ownerId);
        var closed = TestSupport.AddRequest(db, ownerId, RequestStatus.Completed);
        var photo = TestSupport.AddPhoto(db, request.Id, "key");
        var closedPhoto = TestSupport.AddPhoto(db, closed.Id, "closed-key");
        await db.SaveChangesAsync();
        var handler = new RequestPhotoHandlers(db, TestSupport.User(Guid.NewGuid(), "Client"), new FakeStorage(), NullLogger<RequestPhotoHandlers>.Instance);

        var foreign = await handler.DeleteAsync(request.Id, photo.Id, CancellationToken.None);
        var ownerHandler = new RequestPhotoHandlers(db, TestSupport.User(ownerId, "Client"), new FakeStorage(), NullLogger<RequestPhotoHandlers>.Instance);
        var notEditable = await ownerHandler.DeleteAsync(closed.Id, closedPhoto.Id, CancellationToken.None);
        var missing = await ownerHandler.DeleteAsync(request.Id, Guid.NewGuid(), CancellationToken.None);

        Assert.Equal("photo_not_found", foreign.Error!.Code);
        Assert.Equal("request_not_editable", notEditable.Error!.Code);
        Assert.Equal("photo_not_found", missing.Error!.Code);
    }

    [Fact]
    public async Task DownloadAllowsOwnerAndAssignedTechnicianOnly()
    {
        using var db = TestSupport.CreateDb();
        var ownerId = Guid.NewGuid();
        var technicianId = Guid.NewGuid();
        var request = TestSupport.AddRequest(db, ownerId, RequestStatus.Accepted, technicianId);
        var photo = TestSupport.AddPhoto(db, request.Id, "key");
        await db.SaveChangesAsync();
        var storage = new FakeStorage();
        storage.Files["key"] = TestSupport.Png();

        var ownerHandler = new RequestPhotoHandlers(db, TestSupport.User(ownerId, "Client"), storage, NullLogger<RequestPhotoHandlers>.Instance);
        var techHandler = new RequestPhotoHandlers(db, TestSupport.User(technicianId, "Technician"), storage, NullLogger<RequestPhotoHandlers>.Instance);
        var strangerHandler = new RequestPhotoHandlers(db, TestSupport.User(Guid.NewGuid(), "Client"), storage, NullLogger<RequestPhotoHandlers>.Instance);

        var ownerMedia = await ownerHandler.DownloadAsync(request.Id, photo.Id, CancellationToken.None);
        var techMedia = await techHandler.DownloadAsync(request.Id, photo.Id, CancellationToken.None);
        var strangerMedia = await strangerHandler.DownloadAsync(request.Id, photo.Id, CancellationToken.None);

        Assert.NotNull(ownerMedia);
        Assert.Equal("image/png", ownerMedia.ContentType);
        Assert.NotNull(techMedia);
        Assert.Null(strangerMedia);
    }

    [Fact]
    public async Task DownloadAllowsEligibleTechnicianForOpenRequest()
    {
        using var db = TestSupport.CreateDb();
        var owner = TestSupport.AddUser(db);
        var technician = TestSupport.AddUser(db, role: UserRole.Technician);
        db.TechnicianProfiles.Add(new TechnicianProfile
        {
            UserId = technician.Id,
            IsAvailable = true,
            AvailableDays = ["Lun"],
            UpdatedAt = DateTimeOffset.UtcNow
        });
        var request = TestSupport.AddRequest(db, owner.Id, RequestStatus.Requested);
        db.TechnicianCategories.Add(new TechnicianCategory { TechnicianId = technician.Id, CategoryId = request.CategoryId });
        var photo = TestSupport.AddPhoto(db, request.Id, "key");
        await db.SaveChangesAsync();
        var storage = new FakeStorage();
        storage.Files["key"] = TestSupport.Png();
        var handler = new RequestPhotoHandlers(db, TestSupport.User(technician.Id, "Technician"), storage, NullLogger<RequestPhotoHandlers>.Instance);

        var media = await handler.DownloadAsync(request.Id, photo.Id, CancellationToken.None);

        Assert.NotNull(media);
        Assert.Equal("image/png", media.ContentType);
    }
}
