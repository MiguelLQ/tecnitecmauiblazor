using Microsoft.EntityFrameworkCore;
using TekniTek.Api.Common.Persistence;
using TekniTek.Api.Domain.Entities;
using TekniTek.Api.Domain.Enums;
using TekniTek.Api.Features.Tracking;
using Xunit;

namespace TekniTek.Api.Tests;

public sealed class ConfirmServiceCompletionTests
{
    private static (Guid OwnerId, Guid TechnicianId, Guid RequestId) Seed(AppDbContext db, RequestStatus status)
    {
        var owner = TestSupport.AddUser(db, role: UserRole.Client);
        var technician = TestSupport.AddUser(db, role: UserRole.Technician);
        db.TechnicianProfiles.Add(new TechnicianProfile
        {
            UserId = technician.Id,
            IsAvailable = true,
            AvailableDays = ["Lun"],
            CompletedJobsCount = 2,
            UpdatedAt = DateTimeOffset.UtcNow
        });
        var request = TestSupport.AddRequest(db, owner.Id, status, technician.Id);
        db.SaveChanges();
        return (owner.Id, technician.Id, request.Id);
    }

    [Fact]
    public async Task OwnerCanConfirmCompletionAndIncrementTechnicianJobs()
    {
        using var db = TestSupport.CreateDb();
        var (ownerId, technicianId, requestId) = Seed(db, RequestStatus.InProgress);

        var result = await new ConfirmServiceCompletionHandler(
                db, TestSupport.User(ownerId, "Client"), new FakeNotifier())
            .HandleAsync(requestId, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(RequestStatus.Completed, result.Value!.Status);
        var request = await db.ServiceRequests.AsNoTracking().SingleAsync(x => x.Id == requestId);
        Assert.Equal(RequestStatus.Completed, request.Status);
        Assert.NotNull(request.CompletedAt);
        var profile = await db.TechnicianProfiles.AsNoTracking().SingleAsync(x => x.UserId == technicianId);
        Assert.Equal(3, profile.CompletedJobsCount);
        Assert.Contains(db.ServiceStatusHistory, x => x.RequestId == requestId && x.Status == RequestStatus.Completed);
    }

    [Fact]
    public async Task OwnerCanConfirmWhileTechnicianIsOnTheWay()
    {
        using var db = TestSupport.CreateDb();
        var (ownerId, _, requestId) = Seed(db, RequestStatus.OnTheWay);

        var result = await new ConfirmServiceCompletionHandler(
                db, TestSupport.User(ownerId, "Client"), new FakeNotifier())
            .HandleAsync(requestId, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(RequestStatus.Completed, result.Value!.Status);
    }

    [Fact]
    public async Task OtherClientCannotConfirmCompletion()
    {
        using var db = TestSupport.CreateDb();
        var (_, _, requestId) = Seed(db, RequestStatus.InProgress);
        var other = TestSupport.AddUser(db, role: UserRole.Client);
        await db.SaveChangesAsync();

        var result = await new ConfirmServiceCompletionHandler(
                db, TestSupport.User(other.Id, "Client"), new FakeNotifier())
            .HandleAsync(requestId, CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("request_not_found", result.Error!.Code);
    }

    [Fact]
    public async Task RequestWithoutTechnicianOrAlreadyCompletedCannotBeConfirmed()
    {
        using var db = TestSupport.CreateDb();
        var owner = TestSupport.AddUser(db, role: UserRole.Client);
        var unassigned = TestSupport.AddRequest(db, owner.Id, RequestStatus.Requested);
        var completed = TestSupport.AddRequest(db, owner.Id, RequestStatus.Completed, Guid.NewGuid());
        await db.SaveChangesAsync();
        var handler = new ConfirmServiceCompletionHandler(
            db, TestSupport.User(owner.Id, "Client"), new FakeNotifier());

        var withoutTechnician = await handler.HandleAsync(unassigned.Id, CancellationToken.None);
        var alreadyCompleted = await handler.HandleAsync(completed.Id, CancellationToken.None);

        Assert.False(withoutTechnician.IsSuccess);
        Assert.Equal("service_not_started", withoutTechnician.Error!.Code);
        Assert.False(alreadyCompleted.IsSuccess);
        Assert.Equal("invalid_status_transition", alreadyCompleted.Error!.Code);
    }
}
