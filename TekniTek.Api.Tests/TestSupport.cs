using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using NetTopologySuite.Geometries;
using TekniTek.Api.Common.Persistence;
using TekniTek.Api.Common.Realtime;
using TekniTek.Api.Common.Security;
using TekniTek.Api.Common.Storage;
using TekniTek.Api.Domain.Entities;
using TekniTek.Api.Domain.Enums;

namespace TekniTek.Api.Tests;

internal static class TestSupport
{
    public static AppDbContext CreateDb()
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();
        using (var pragma = connection.CreateCommand())
        {
            pragma.CommandText = "PRAGMA foreign_keys = OFF;";
            pragma.ExecuteNonQuery();
        }
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        var db = new SqliteTestAppDbContext(options);
        db.Database.EnsureCreated();
        return db;
    }

    public static CurrentUser User(Guid id, params string[] roles)
    {
        var claims = new List<Claim> { new(ClaimTypes.NameIdentifier, id.ToString()) };
        claims.AddRange(roles.Select(role => new Claim(ClaimTypes.Role, role)));
        var accessor = new TestHttpContextAccessor
        {
            HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity(claims, "Test"))
            }
        };
        return new CurrentUser(accessor);
    }

    public static ServiceRequest AddRequest(
        AppDbContext db,
        Guid clientId,
        RequestStatus status = RequestStatus.Requested,
        Guid? assignedTechnicianId = null)
    {
        var category = new ServiceCategory { Id = 1, Name = "Plomería", IconName = "wrench", Slug = "plomeria" };
        if (!db.ServiceCategories.Any(x => x.Id == category.Id))
            db.ServiceCategories.Add(category);

        var request = new ServiceRequest
        {
            Id = Guid.NewGuid(),
            ClientId = clientId,
            CategoryId = category.Id,
            Title = "Fuga de agua",
            Description = "Hay una fuga debajo del lavabo.",
            Address = "Av. Prueba 123",
            Location = new Point(-77.04, -12.04) { SRID = 4326 },
            ScheduledAt = DateTimeOffset.UtcNow.AddDays(1),
            Status = status,
            AssignedTechnicianId = assignedTechnicianId,
            CreatedAt = DateTimeOffset.UtcNow
        };
        db.ServiceRequests.Add(request);
        return request;
    }

    public static RequestPhoto AddPhoto(AppDbContext db, Guid requestId, string key)
    {
        var photo = new RequestPhoto
        {
            Id = Guid.NewGuid(),
            RequestId = requestId,
            ImageUrl = key,
            UploadedAt = DateTimeOffset.UtcNow
        };
        db.RequestPhotos.Add(photo);
        return photo;
    }

    public static User AddUser(AppDbContext db, Guid? id = null, UserRole role = UserRole.Client, string? avatarUrl = null)
    {
        var user = new User
        {
            Id = id ?? Guid.NewGuid(),
            FullName = "Usuario de Prueba",
            Email = $"{Guid.NewGuid():N}@teknitek.test",
            PasswordHash = "hash",
            Phone = "+51 900 000 000",
            Role = role,
            AvatarUrl = avatarUrl,
            IsActive = true,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };
        db.Users.Add(user);
        return user;
    }

    public static byte[] Png() =>
    [
        137, 80, 78, 71, 13, 10, 26, 10, 0, 0, 0, 0, 1, 2, 3, 4
    ];

    public static byte[] Jpeg() =>
    [
        0xFF, 0xD8, 0xFF, 0xE0, 0, 0, 0, 0, 0, 0, 0, 0
    ];

    public static byte[] WebP() =>
    [
        (byte)'R', (byte)'I', (byte)'F', (byte)'F', 0, 0, 0, 0,
        (byte)'W', (byte)'E', (byte)'B', (byte)'P', 0, 0, 0, 0
    ];

    public static IFormFile FormFile(byte[] bytes, string contentType, string fileName = "foto.png")
    {
        var stream = new MemoryStream(bytes);
        return new FormFile(stream, 0, bytes.Length, "file", fileName)
        {
            Headers = new HeaderDictionary(),
            ContentType = contentType
        };
    }
}

/// <summary>Accesor de contexto por instancia para no compartir el AsyncLocal estático de HttpContextAccessor entre usuarios de prueba.</summary>
internal sealed class TestHttpContextAccessor : IHttpContextAccessor
{
    public HttpContext? HttpContext { get; set; }
}

/// <summary>Contexto SQLite en memoria que adapta los tipos PostGIS/arrays para pruebas sin PostgreSQL.</summary>
internal sealed class SqliteTestAppDbContext(DbContextOptions<AppDbContext> options) : AppDbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        var pointConverter = new ValueConverter<Point, string>(
            point => $"{point.X}|{point.Y}",
            value => new Point(double.Parse(value.Split('|')[1]), double.Parse(value.Split('|')[0])) { SRID = 4326 });
        var daysConverter = new ValueConverter<string[], string>(
            days => string.Join('|', days),
            value => value.Split('|'));

        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            foreach (var property in entityType.GetProperties().ToList())
            {
                property.SetDefaultValueSql(null);
                if (property.ClrType == typeof(Point))
                {
                    property.SetValueConverter(pointConverter);
                    property.SetColumnType("TEXT");
                }
                if (property.ClrType == typeof(string[]))
                {
                    property.SetValueConverter(daysConverter);
                    property.SetColumnType("TEXT");
                }
            }

            var mutableType = (IMutableEntityType)entityType;
            foreach (var index in mutableType.GetIndexes().Where(i =>
                         i.GetDatabaseName() is "idx_solicitudes_ubicacion" or "idx_perfiles_tecnicos_ubicacion").ToList())
                mutableType.RemoveIndex(index);
        }
    }
}

internal sealed class FakeStorage : IFileStorageService
{
    public Dictionary<string, byte[]> Files { get; } = [];
    public List<string> SavedKeys { get; } = [];
    public List<string> DeletedKeys { get; } = [];
    public bool IsCloudinary { get; set; } = true;
    public bool ThrowOnDelete { get; set; }
    public HashSet<string> ThrowOnDeleteKeys { get; } = [];
    public Func<string?>? UrlFactory { get; set; }

    public Task<string> SaveAsync(Stream content, string extension, string folder, CancellationToken cancellationToken)
    {
        using var buffer = new MemoryStream();
        content.CopyTo(buffer);
        var key = $"{folder}/{Guid.NewGuid():N}{extension}";
        Files[key] = buffer.ToArray();
        SavedKeys.Add(key);
        return Task.FromResult(key);
    }

    public Task<Stream?> OpenReadAsync(string key, CancellationToken cancellationToken) =>
        Task.FromResult<Stream?>(Files.TryGetValue(key, out var bytes) ? new MemoryStream(bytes) : null);

    public Task DeleteAsync(string key, CancellationToken cancellationToken)
    {
        DeletedKeys.Add(key);
        if (ThrowOnDelete || ThrowOnDeleteKeys.Contains(key))
            throw new InvalidOperationException("Fallo de borrado simulado.");
        Files.Remove(key);
        return Task.CompletedTask;
    }

    public string? GetPublicUrl(string key, int maxWidth = 1200, int? squareSize = null)
    {
        if (UrlFactory is not null)
            return UrlFactory();
        return IsCloudinary ? $"https://res.cloudinary.test/{key}" : null;
    }

    public string? TryGetPublicIdFromUrl(string? url)
    {
        if (string.IsNullOrWhiteSpace(url))
            return null;
        const string marker = "https://res.cloudinary.test/";
        return url.StartsWith(marker, StringComparison.Ordinal) ? url[marker.Length..] : null;
    }
}

internal sealed class FakeNotifier : IMarketplaceNotifier
{
    public List<(Guid RequestId, IReadOnlyCollection<Guid> Technicians)> Cancelled { get; } = [];

    public Task ProposalSubmittedAsync(Guid clientId, Guid requestId, Guid proposalId, CancellationToken cancellationToken) => Task.CompletedTask;
    public Task ProposalAcceptedAsync(Guid clientId, Guid technicianId, Guid requestId, CancellationToken cancellationToken) => Task.CompletedTask;

    public Task RequestCancelledAsync(Guid clientId, IReadOnlyCollection<Guid> technicianIds, Guid requestId, CancellationToken cancellationToken)
    {
        Cancelled.Add((requestId, technicianIds));
        return Task.CompletedTask;
    }

    public Task ServiceLocationUpdatedAsync(Guid requestId, double latitude, double longitude, DateTimeOffset updatedAt, CancellationToken cancellationToken) => Task.CompletedTask;
    public Task ServiceStatusUpdatedAsync(Guid clientId, Guid technicianId, Guid requestId, RequestStatus status, CancellationToken cancellationToken) => Task.CompletedTask;
    public Task ChatMessageSentAsync(Guid requestId, Guid messageId, Guid senderId, string text, DateTimeOffset createdAt, CancellationToken cancellationToken) => Task.CompletedTask;
}
