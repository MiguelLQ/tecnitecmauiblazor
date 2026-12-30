using FluentValidation;
using Microsoft.EntityFrameworkCore;
using TekniTek.Api.Contracts;
using TekniTek.Api.Domain.Entities;
using TekniTek.Api.Domain.Enums;
using TekniTek.Api.Features.Notifications;
using TekniTek.Api.Features.Proposals;
using TekniTek.Api.Features.Reviews;
using TekniTek.Api.Features.Tracking;
using Xunit;

namespace TekniTek.Api.Tests;

public sealed class ConditionalTransitionTests
{
    [Fact]
    public async Task Accepting_one_proposal_assigns_request_and_rejects_competing_proposals()
    {
        using var db = TestSupport.CreateDb();
        var client = TestSupport.AddUser(db, role: UserRole.Client);
        var technicianA = TestSupport.AddUser(db, role: UserRole.Technician);
        var technicianB = TestSupport.AddUser(db, role: UserRole.Technician);
        var request = TestSupport.AddRequest(db, client.Id);
        var proposalA = new Proposal
        {
            Id = Guid.NewGuid(), RequestId = request.Id, TechnicianId = technicianA.Id, OfferedPrice = 120,
            Message = "Propuesta A", EstimatedArrivalMinutes = 20, Status = ProposalStatus.Pending,
            CreatedAt = DateTimeOffset.UtcNow
        };
        var proposalB = new Proposal
        {
            Id = Guid.NewGuid(), RequestId = request.Id, TechnicianId = technicianB.Id, OfferedPrice = 140,
            Message = "Propuesta B", EstimatedArrivalMinutes = 30, Status = ProposalStatus.Pending,
            CreatedAt = DateTimeOffset.UtcNow
        };
        db.Proposals.AddRange(proposalA, proposalB);
        await db.SaveChangesAsync();

        var handler = new AcceptProposalHandler(
            db,
            TestSupport.User(client.Id, "Client"),
            new FakeNotifier(),
            new NotificationService(db));
        var result = await handler.HandleAsync(request.Id, proposalA.Id, CancellationToken.None);
        var second = await handler.HandleAsync(request.Id, proposalB.Id, CancellationToken.None);

        Assert.True(result.IsSuccess, $"{result.Error?.Code}: {result.Error?.Message}");
        Assert.Equal("request_already_assigned", second.Error?.Code);
        var updatedRequest = await db.ServiceRequests.AsNoTracking().SingleAsync(x => x.Id == request.Id);
        Assert.Equal(RequestStatus.Accepted, updatedRequest.Status);
        Assert.Equal(technicianA.Id, updatedRequest.AssignedTechnicianId);
        Assert.Equal(120, updatedRequest.AgreedPrice);
        var proposals = await db.Proposals.AsNoTracking().ToListAsync();
        Assert.Equal(ProposalStatus.Accepted, proposals.Single(x => x.Id == proposalA.Id).Status);
        Assert.Equal(ProposalStatus.Rejected, proposals.Single(x => x.Id == proposalB.Id).Status);
        Assert.Contains(db.ServiceStatusHistory, x => x.RequestId == request.Id && x.Status == RequestStatus.Accepted);
    }

    [Fact]
    public async Task Technician_advances_status_conditionally_and_counts_completion_once()
    {
        using var db = TestSupport.CreateDb();
        var client = TestSupport.AddUser(db, role: UserRole.Client);
        var technician = TestSupport.AddUser(db, role: UserRole.Technician);
        db.TechnicianProfiles.Add(new TechnicianProfile
        {
            UserId = technician.Id, IsAvailable = true, AvailableDays = ["Lun"],
            CompletedJobsCount = 1, UpdatedAt = DateTimeOffset.UtcNow
        });
        var request = TestSupport.AddRequest(db, client.Id, RequestStatus.Accepted, technician.Id);
        await db.SaveChangesAsync();

        var handler = new UpdateServiceStatusHandler(
            db, TestSupport.User(technician.Id, "Technician"), new FakeNotifier());
        var onTheWay = await handler.HandleAsync(request.Id, RequestStatus.OnTheWay, CancellationToken.None);
        var invalidRepeat = await handler.HandleAsync(request.Id, RequestStatus.OnTheWay, CancellationToken.None);
        var inProgress = await handler.HandleAsync(request.Id, RequestStatus.InProgress, CancellationToken.None);
        var completed = await handler.HandleAsync(request.Id, RequestStatus.Completed, CancellationToken.None);

        Assert.True(onTheWay.IsSuccess);
        Assert.Equal("invalid_status_transition", invalidRepeat.Error?.Code);
        Assert.True(inProgress.IsSuccess);
        Assert.True(completed.IsSuccess);
        var profile = await db.TechnicianProfiles.AsNoTracking().SingleAsync(x => x.UserId == technician.Id);
        Assert.Equal(2, profile.CompletedJobsCount);
        var updated = await db.ServiceRequests.AsNoTracking().SingleAsync(x => x.Id == request.Id);
        Assert.Equal(RequestStatus.Completed, updated.Status);
        Assert.NotNull(updated.CompletedAt);
        Assert.Equal(3, db.ServiceStatusHistory.Count(x => x.RequestId == request.Id));
    }

    [Fact]
    public async Task Creating_review_updates_profile_and_rejects_duplicates()
    {
        using var db = TestSupport.CreateDb();
        var client = TestSupport.AddUser(db, role: UserRole.Client);
        var technician = TestSupport.AddUser(db, role: UserRole.Technician);
        db.TechnicianProfiles.Add(new TechnicianProfile
        {
            UserId = technician.Id, IsAvailable = true, AvailableDays = ["Lun"],
            UpdatedAt = DateTimeOffset.UtcNow
        });
        var request = TestSupport.AddRequest(db, client.Id, RequestStatus.Completed, technician.Id);
        await db.SaveChangesAsync();

        var validator = new CreateReviewValidator();
        var handler = new CreateReviewHandler(db, TestSupport.User(client.Id, "Client"), validator);
        var command = new CreateReviewRequest
        {
            Rating = 5, PunctualityScore = 4, QualityScore = 5, Comment = "Buen trabajo"
        };
        var result = await handler.HandleAsync(request.Id, command, CancellationToken.None);
        var duplicate = await handler.HandleAsync(request.Id, command, CancellationToken.None);

        Assert.True(result.IsSuccess, $"{result.Error?.Code}: {result.Error?.Message}");
        Assert.Equal("review_already_submitted", duplicate.Error?.Code);
        var profile = await db.TechnicianProfiles.AsNoTracking().SingleAsync(x => x.UserId == technician.Id);
        Assert.Equal(1, profile.ReviewCount);
        Assert.Equal(5m, profile.AverageRating);
        Assert.Equal(4m, profile.AveragePunctuality);
        Assert.Equal(5m, profile.AverageQuality);
    }
}
