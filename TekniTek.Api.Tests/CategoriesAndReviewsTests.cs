using FluentValidation;
using Microsoft.EntityFrameworkCore;
using TekniTek.Api.Common.Persistence;
using TekniTek.Api.Common.Security;
using TekniTek.Api.Contracts;
using TekniTek.Api.Domain.Entities;
using TekniTek.Api.Domain.Enums;
using TekniTek.Api.Features.Categories;
using TekniTek.Api.Features.Admin;
using TekniTek.Api.Features.Requests;
using TekniTek.Api.Features.Reviews;
using Xunit;

namespace TekniTek.Api.Tests;

public sealed class CategoriesAndReviewsTests
{
    [Fact]
    public async Task Inactive_category_is_hidden_and_cannot_create_request()
    {
        using var db = TestSupport.CreateDb();
        var client = TestSupport.AddUser(db, role: UserRole.Client);
        db.ServiceCategories.AddRange(
            new ServiceCategory { Id = 100, Name = "Visible", IconName = "wrench", Slug = "visible-test", IsActive = true },
            new ServiceCategory { Id = 101, Name = "Oculta", IconName = "wrench", Slug = "oculta-test", IsActive = false });
        db.SaveChanges();

        var categories = await new GetCategoriesHandler(db).HandleAsync(CancellationToken.None);
        Assert.Contains(categories, x => x.Id == 100);
        Assert.DoesNotContain(categories, x => x.Id == 101);

        var command = new CreateServiceRequestRequest
        {
            CategoryId = 101, Title = "Solicitud válida", Description = "Descripción suficientemente larga.",
            Address = "Av. Prueba 123", Latitude = -12.04, Longitude = -77.04,
            ScheduledAt = DateTimeOffset.UtcNow.AddHours(2)
        };
        var result = await new CreateServiceRequestHandler(
            db, TestSupport.User(client.Id, "Client"), new CreateServiceRequestValidator())
            .HandleAsync(command, CancellationToken.None);
        Assert.Equal("category_not_found", result.Error?.Code);
    }

    [Fact]
    public async Task Request_without_gps_uses_client_default_location()
    {
        using var db = TestSupport.CreateDb();
        var client = TestSupport.AddUser(db, role: UserRole.Client);
        client.DefaultLocation = new NetTopologySuite.Geometries.Point(-77.04, -12.04) { SRID = 4326 };
        db.ServiceCategories.Add(new ServiceCategory { Id = 102, Name = "Gasfitería", IconName = "wrench", Slug = "gasfiteria-test", IsActive = true });
        db.SaveChanges();

        var command = new CreateServiceRequestRequest
        {
            CategoryId = 102, Title = "Solicitud sin GPS", Description = "Descripción suficientemente larga.",
            Address = "Av. Manual 456", ScheduledAt = DateTimeOffset.UtcNow.AddHours(2)
        };
        var result = await new CreateServiceRequestHandler(
                db, TestSupport.User(client.Id, "Client"), new CreateServiceRequestValidator())
            .HandleAsync(command, CancellationToken.None);

        Assert.True(result.IsSuccess, $"{result.Error?.Code}: {result.Error?.Message}");
        var request = await db.ServiceRequests.AsNoTracking().SingleAsync(x => x.Id == result.Value!.RequestId);
        Assert.NotNull(request.Location);
        Assert.Equal(-77.04, request.Location!.X, 4);
        Assert.Equal(-12.04, request.Location.Y, 4);
        Assert.Contains(db.ServiceStatusHistory, x => x.RequestId == request.Id);
    }

    [Fact]
    public async Task Admin_category_slug_cannot_be_duplicated()
    {
        using var db = TestSupport.CreateDb();
        var admin = TestSupport.AddUser(db, role: UserRole.Admin);
        db.SaveChanges();
        var handler = new AdminCategoriesHandler(
            db, new CreateServiceCategoryValidator(), new UpdateServiceCategoryValidator(),
            new AdminAuditService(db, TestSupport.User(admin.Id, "Admin")));
        var first = await handler.CreateAsync(
            new CreateServiceCategoryRequest { Name = "Plomería", IconName = "wrench", Slug = "plomeria" }, CancellationToken.None);
        var duplicate = await handler.CreateAsync(
            new CreateServiceCategoryRequest { Name = "Plomería 2", IconName = "wrench", Slug = "plomeria" }, CancellationToken.None);
        Assert.True(first.IsSuccess);
        Assert.Equal("slug_already_exists", duplicate.Error?.Code);
    }

    [Fact]
    public void Review_request_has_a_unique_database_index_for_concurrent_submissions()
    {
        using var db = TestSupport.CreateDb();
        var index = db.Model.FindEntityType(typeof(Review))!.GetIndexes()
            .Single(x => x.Properties.Count == 1 && x.Properties[0].Name == nameof(Review.RequestId));
        Assert.True(index.IsUnique);
    }
}
