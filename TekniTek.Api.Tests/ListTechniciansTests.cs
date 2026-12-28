using TekniTek.Api.Common.Search;
using TekniTek.Api.Domain.Entities;
using TekniTek.Api.Domain.Enums;
using TekniTek.Api.Features.Technicians;
using Xunit;

namespace TekniTek.Api.Tests;

public sealed class ListTechniciansTests
{
    private static (Guid Electricista, Guid Gasfitero, Guid Inactivo) Seed(TekniTek.Api.Common.Persistence.AppDbContext db)
    {
        db.ServiceCategories.AddRange(
            new ServiceCategory { Id = 201, Name = "Electricidad", IconName = "zap", Slug = "electricidad-test", IsActive = true },
            new ServiceCategory { Id = 202, Name = "Gasfitería", IconName = "wrench", Slug = "gasfiteria-test", IsActive = true },
            new ServiceCategory { Id = 203, Name = "Oculta", IconName = "tool", Slug = "oculta-test", IsActive = false });

        var electricista = TestSupport.AddUser(db, role: UserRole.Technician);
        electricista.FullName = "Ana Torres";
        var gasfitero = TestSupport.AddUser(db, role: UserRole.Technician);
        gasfitero.FullName = "Beto Ruiz";
        var inactivo = TestSupport.AddUser(db, role: UserRole.Technician);
        inactivo.FullName = "Ana Inactiva";
        inactivo.IsActive = false;

        db.TechnicianProfiles.AddRange(
            new TechnicianProfile
            {
                UserId = electricista.Id, Headline = "Electricista certificada", IsAvailable = true,
                AverageRating = 4.8m, CompletedJobsCount = 10, UpdatedAt = DateTimeOffset.UtcNow
            },
            new TechnicianProfile
            {
                UserId = gasfitero.Id, Headline = "Gasfitero experimentado", IsAvailable = false,
                AverageRating = 4.2m, CompletedJobsCount = 3, UpdatedAt = DateTimeOffset.UtcNow
            },
            new TechnicianProfile
            {
                UserId = inactivo.Id, Headline = "Electricista oculta", IsAvailable = true,
                AverageRating = 5.0m, CompletedJobsCount = 20, UpdatedAt = DateTimeOffset.UtcNow
            });
        db.TechnicianCategories.AddRange(
            new TechnicianCategory { TechnicianId = electricista.Id, CategoryId = 201 },
            new TechnicianCategory { TechnicianId = electricista.Id, CategoryId = 203 },
            new TechnicianCategory { TechnicianId = gasfitero.Id, CategoryId = 202 },
            new TechnicianCategory { TechnicianId = inactivo.Id, CategoryId = 201 });
        db.SaveChanges();
        return (electricista.Id, gasfitero.Id, inactivo.Id);
    }

    [Fact]
    public async Task List_filters_active_technicians_by_search_category_and_availability()
    {
        using var db = TestSupport.CreateDb();
        var (electricistaId, gasfiteroId, inactivoId) = Seed(db);
        var handler = new ListTechniciansHandler(db);

        var all = await handler.HandleAsync(new ListTechniciansQuery(), CancellationToken.None);
        var byHeadline = await handler.HandleAsync(new ListTechniciansQuery(Search: "certificada"), CancellationToken.None);
        var byCategoryName = await handler.HandleAsync(new ListTechniciansQuery(Search: "electricidad"), CancellationToken.None);
        var byCategory = await handler.HandleAsync(new ListTechniciansQuery(CategoryId: 201), CancellationToken.None);
        var hiddenCategory = await handler.HandleAsync(new ListTechniciansQuery(CategoryId: 203), CancellationToken.None);
        var available = await handler.HandleAsync(new ListTechniciansQuery(AvailableOnly: true), CancellationToken.None);

        Assert.Equal([electricistaId, gasfiteroId], all.Items.Select(x => x.TechnicianId));
        Assert.DoesNotContain(all.Items, x => x.TechnicianId == inactivoId);
        Assert.Equal(electricistaId, Assert.Single(byHeadline.Items).TechnicianId);
        Assert.Equal(electricistaId, Assert.Single(byCategoryName.Items).TechnicianId);
        Assert.Equal(electricistaId, Assert.Single(byCategory.Items).TechnicianId);
        Assert.Empty(hiddenCategory.Items);
        Assert.Equal(electricistaId, Assert.Single(available.Items).TechnicianId);
    }

    [Fact]
    public async Task List_paginates_with_has_more()
    {
        using var db = TestSupport.CreateDb();
        Seed(db);
        var handler = new ListTechniciansHandler(db);

        var first = await handler.HandleAsync(new ListTechniciansQuery(Page: 1, PageSize: 1), CancellationToken.None);
        var second = await handler.HandleAsync(new ListTechniciansQuery(Page: 2, PageSize: 1), CancellationToken.None);

        Assert.Single(first.Items);
        Assert.True(first.HasMore);
        Assert.Single(second.Items);
        Assert.False(second.HasMore);
    }

    [Fact]
    public void Like_pattern_escapes_wildcards()
    {
        Assert.Equal("%100\\%\\_a\\\\b%", LikePattern.Contains("100%_a\\b"));
    }
}
