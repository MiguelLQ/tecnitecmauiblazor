using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using TekniTek.Api.Domain.Entities;
using TekniTek.Api.Domain.Enums;
using TekniTek.Api.Features.Requests;
using Xunit;

namespace TekniTek.Api.Tests;

/// <summary>Cancelación de solicitud y limpieza de fotos asociadas.</summary>
public sealed class CancelRequestTests
{
    [Fact]
    public async Task CancelDeletesAllPhotosFromStorageEvenIfOneDeleteFails()
    {
        using var db = TestSupport.CreateDb();
        var ownerId = Guid.NewGuid();
        var technicianId = Guid.NewGuid();
        var request = TestSupport.AddRequest(db, ownerId, RequestStatus.Accepted, technicianId);
        TestSupport.AddPhoto(db, request.Id, "key-1");
        TestSupport.AddPhoto(db, request.Id, "key-2");
        db.Proposals.Add(new Proposal
        {
            Id = Guid.NewGuid(),
            RequestId = request.Id,
            TechnicianId = technicianId,
            OfferedPrice = 100,
            Message = "Propuesta",
            EstimatedArrivalMinutes = 30,
            Status = ProposalStatus.Pending,
            CreatedAt = DateTimeOffset.UtcNow
        });
        await db.SaveChangesAsync();
        var storage = new FakeStorage { ThrowOnDeleteKeys = { "key-1" } };
        var notifier = new FakeNotifier();
        var handler = new CancelRequestHandler(
            db,
            TestSupport.User(ownerId, "Client"),
            notifier,
            storage,
            NullLogger<CancelRequestHandler>.Instance);

        var result = await handler.HandleAsync(request.Id, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(RequestStatus.Cancelled, result.Value);
        Assert.Empty(await db.RequestPhotos.ToListAsync());
        Assert.Equal(2, storage.DeletedKeys.Count);
        Assert.Contains("key-1", storage.DeletedKeys);
        Assert.Contains("key-2", storage.DeletedKeys);
        Assert.Single(notifier.Cancelled);
        Assert.Equal(technicianId, Assert.Single(notifier.Cancelled[0].Technicians));
    }

    [Fact]
    public async Task CancelRejectsMissingForeignOrNonCancellableRequest()
    {
        using var db = TestSupport.CreateDb();
        var ownerId = Guid.NewGuid();
        var request = TestSupport.AddRequest(db, ownerId, RequestStatus.Completed);
        await db.SaveChangesAsync();
        var handler = new CancelRequestHandler(
            db,
            TestSupport.User(ownerId, "Client"),
            new FakeNotifier(),
            new FakeStorage(),
            NullLogger<CancelRequestHandler>.Instance);

        var missing = await handler.HandleAsync(Guid.NewGuid(), CancellationToken.None);
        var completed = await handler.HandleAsync(request.Id, CancellationToken.None);

        Assert.Equal("request_not_found", missing.Error!.Code);
        Assert.Equal("request_not_cancellable", completed.Error!.Code);
    }
}
