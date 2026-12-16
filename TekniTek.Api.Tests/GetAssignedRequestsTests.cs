using Microsoft.EntityFrameworkCore;
using TekniTek.Api.Common.Persistence;
using TekniTek.Api.Domain.Entities;
using TekniTek.Api.Domain.Enums;
using TekniTek.Api.Features.Requests;
using Xunit;

namespace TekniTek.Api.Tests;

public sealed class GetAssignedRequestsTests
{
    [Fact]
    public async Task ReturnsOnlyRequestsAssignedToAuthenticatedTechnicianWithActiveFirst()
    {
        using var db = TestSupport.CreateDb();
        var client = TestSupport.AddUser(db, role: UserRole.Client);
        var technician = TestSupport.AddUser(db, role: UserRole.Technician);
        var otherTechnician = TestSupport.AddUser(db, role: UserRole.Technician);
        var completed = TestSupport.AddRequest(db, client.Id, RequestStatus.Completed, technician.Id);
        var accepted = TestSupport.AddRequest(db, client.Id, RequestStatus.Accepted, technician.Id);
        accepted.Title = "Trabajo aceptado";
        var inProgress = TestSupport.AddRequest(db, client.Id, RequestStatus.InProgress, technician.Id);
        TestSupport.AddRequest(db, client.Id, RequestStatus.Accepted, otherTechnician.Id);
        TestSupport.AddRequest(db, client.Id, RequestStatus.Requested);
        var photo = TestSupport.AddPhoto(db, accepted.Id, "requests/foto.jpg");
        await db.SaveChangesAsync();

        var storage = new FakeStorage { IsCloudinary = true };
        var result = await new GetAssignedRequestsHandler(
                db, TestSupport.User(technician.Id, "Technician"), storage)
            .HandleAsync(CancellationToken.None);

        Assert.Equal(3, result.Count);
        Assert.DoesNotContain(result.Items, item => item.RequestId == completed.Id && item.Status != RequestStatus.Completed);
        Assert.All(result.Items, item => Assert.Contains(item.RequestId, new[] { completed.Id, accepted.Id, inProgress.Id }));
        Assert.Equal(2, result.Items.Take(2).Count(item => item.Status is RequestStatus.Accepted or RequestStatus.InProgress));
        Assert.Equal(RequestStatus.Completed, result.Items[^1].Status);
        var acceptedItem = result.Items.Single(item => item.RequestId == accepted.Id);
        Assert.Equal("Trabajo aceptado", acceptedItem.Title);
        Assert.Equal("Av. Prueba 123", acceptedItem.Address);
        Assert.Equal($"https://res.cloudinary.test/{photo.ImageUrl}", acceptedItem.PhotoUrl);
    }

    [Fact]
    public async Task ReturnsEmptyListWhenTechnicianHasNoAssignedRequests()
    {
        using var db = TestSupport.CreateDb();
        var technician = TestSupport.AddUser(db, role: UserRole.Technician);
        await db.SaveChangesAsync();

        var result = await new GetAssignedRequestsHandler(
                db, TestSupport.User(technician.Id, "Technician"), new FakeStorage())
            .HandleAsync(CancellationToken.None);

        Assert.Empty(result.Items);
        Assert.Equal(0, result.Count);
    }
}
