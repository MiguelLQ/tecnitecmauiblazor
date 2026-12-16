using Microsoft.EntityFrameworkCore;
using TekniTek.Api.Domain.Entities;
using TekniTek.Api.Domain.Enums;
using TekniTek.Api.Features.Requests;
using Xunit;

namespace TekniTek.Api.Tests;

/// <summary>Privacidad de fotos en el detalle: cliente, técnico asignado y técnico elegible.</summary>
public sealed class RequestDetailPhotoTests
{
    [Fact]
    public async Task OwnerAndAssignedTechnicianSeePrivatePhotoItems()
    {
        using var db = TestSupport.CreateDb();
        var owner = TestSupport.AddUser(db);
        var technician = TestSupport.AddUser(db, role: UserRole.Technician);
        var request = TestSupport.AddRequest(db, owner.Id, RequestStatus.Accepted, technician.Id);
        var photo = TestSupport.AddPhoto(db, request.Id, "teknitek/requests/foto");
        await db.SaveChangesAsync();

        var ownerResult = await new GetRequestDetailHandler(db, TestSupport.User(owner.Id, "Client"), new FakeStorage())
            .HandleAsync(request.Id, CancellationToken.None);
        var technicianResult = await new GetRequestDetailHandler(db, TestSupport.User(technician.Id, "Technician"), new FakeStorage())
            .HandleAsync(request.Id, CancellationToken.None);

        Assert.NotNull(ownerResult);
        Assert.Equal(photo.Id, Assert.Single(ownerResult.PhotoItems!).PhotoId);
        Assert.Equal($"https://res.cloudinary.test/teknitek/requests/foto", Assert.Single(ownerResult.Photos));
        Assert.NotNull(technicianResult);
        Assert.Single(technicianResult.PhotoItems!);
    }

    [Fact]
    public async Task EligibleUnassignedTechnicianDoesNotReceivePhotos()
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
        TestSupport.AddPhoto(db, request.Id, "teknitek/requests/private");
        await db.SaveChangesAsync();

        var result = await new GetRequestDetailHandler(
                db, TestSupport.User(technician.Id, "Technician"), new FakeStorage())
            .HandleAsync(request.Id, CancellationToken.None);

        Assert.NotNull(result);
        Assert.Empty(result.PhotoItems!);
        Assert.Empty(result.Photos);
    }
}
