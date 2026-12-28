using System.Net;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using TekniTek.Api.Common.Geocoding;
using TekniTek.Api.Contracts;
using TekniTek.Api.Domain.Entities;
using TekniTek.Api.Domain.Enums;
using TekniTek.Api.Features.Requests;
using Xunit;

namespace TekniTek.Api.Tests;

public sealed class GeocodingTests
{
    private static CreateServiceRequestRequest Command() => new()
    {
        CategoryId = 105,
        Title = "Solicitud sin GPS",
        Description = "Descripción suficientemente larga.",
        Address = "  Av. Prueba 123, Lima  ",
        ScheduledAt = DateTimeOffset.UtcNow.AddHours(2)
    };

    private static void SeedCategory(TekniTek.Api.Common.Persistence.AppDbContext db) =>
        db.ServiceCategories.Add(new ServiceCategory
        {
            Id = 105, Name = "Gasfitería", IconName = "wrench", Slug = "gasfiteria-geo", IsActive = true
        });

    [Fact]
    public async Task Request_without_gps_geocodes_address_when_client_has_no_previous_location()
    {
        using var db = TestSupport.CreateDb();
        var client = TestSupport.AddUser(db, role: UserRole.Client);
        SeedCategory(db);
        await db.SaveChangesAsync();
        var geocoder = new FakeGeocoder { Result = new GeoPoint(-12.0464, -77.0428) };
        var handler = new CreateServiceRequestHandler(
            db, TestSupport.User(client.Id, "Client"), new CreateServiceRequestValidator(), null, geocoder);

        var result = await handler.HandleAsync(Command(), CancellationToken.None);

        Assert.True(result.IsSuccess, $"{result.Error?.Code}: {result.Error?.Message}");
        Assert.Equal(1, geocoder.Calls);
        Assert.Equal("Av. Prueba 123, Lima", geocoder.LastAddress);
        var request = await db.ServiceRequests.AsNoTracking().SingleAsync(x => x.Id == result.Value!.RequestId);
        Assert.NotNull(request.Location);
        Assert.Equal(-77.0428, request.Location!.X, 4);
        Assert.Equal(-12.0464, request.Location.Y, 4);
    }

    [Fact]
    public async Task Request_without_gps_does_not_call_geocoder_when_client_has_default_location()
    {
        using var db = TestSupport.CreateDb();
        var client = TestSupport.AddUser(db, role: UserRole.Client);
        client.DefaultLocation = new NetTopologySuite.Geometries.Point(-77.04, -12.04) { SRID = 4326 };
        SeedCategory(db);
        await db.SaveChangesAsync();
        var geocoder = new FakeGeocoder { Result = new GeoPoint(-12.9, -77.9) };
        var handler = new CreateServiceRequestHandler(
            db, TestSupport.User(client.Id, "Client"), new CreateServiceRequestValidator(), null, geocoder);

        var result = await handler.HandleAsync(Command(), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(0, geocoder.Calls);
        var request = await db.ServiceRequests.AsNoTracking().SingleAsync(x => x.Id == result.Value!.RequestId);
        Assert.Equal(-77.04, request.Location!.X, 4);
        Assert.Equal(-12.04, request.Location.Y, 4);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Geocoder_failure_or_no_result_does_not_block_request_creation(bool throwError)
    {
        using var db = TestSupport.CreateDb();
        var client = TestSupport.AddUser(db, role: UserRole.Client);
        SeedCategory(db);
        await db.SaveChangesAsync();
        var geocoder = new FakeGeocoder
        {
            Result = null,
            Exception = throwError ? new HttpRequestException("sin red") : null
        };
        var handler = new CreateServiceRequestHandler(
            db, TestSupport.User(client.Id, "Client"), new CreateServiceRequestValidator(), null, geocoder);

        var result = await handler.HandleAsync(Command(), CancellationToken.None);

        Assert.True(result.IsSuccess, $"{result.Error?.Code}: {result.Error?.Message}");
        Assert.Equal(1, geocoder.Calls);
        var request = await db.ServiceRequests.AsNoTracking().SingleAsync(x => x.Id == result.Value!.RequestId);
        Assert.Null(request.Location);
    }

    [Fact]
    public async Task Nominatim_service_parses_result_caches_and_encodes_query()
    {
        var handlerStub = new StubHttpHandler(_ => JsonResponse(
            """[{"lat":"-12.0464","lon":"-77.0428","display_name":"Lima"}]"""));
        using var http = new HttpClient(handlerStub) { BaseAddress = new Uri("https://geo.test/") };
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var service = new NominatimGeocodingService(
            http, new GeocodingOptions { Enabled = true, CacheMinutes = 60 }, cache);

        var first = await service.GeocodeAsync("Av. Prueba 123, Lima", CancellationToken.None);
        var second = await service.GeocodeAsync("av. prueba 123, lima", CancellationToken.None);

        Assert.NotNull(first);
        Assert.Equal(-12.0464, first!.Latitude, 4);
        Assert.Equal(-77.0428, first.Longitude, 4);
        Assert.Equal(first, second);
        Assert.Equal(1, handlerStub.Calls);
        Assert.Contains("format=jsonv2", handlerStub.LastRequest!.RequestUri!.Query);
        Assert.Contains("limit=1", handlerStub.LastRequest.RequestUri.Query);
        Assert.Contains("q=Av.%20Prueba%20123%2C%20Lima", handlerStub.LastRequest.RequestUri.Query);
    }

    [Theory]
    [InlineData("[]")]
    [InlineData("""[{"lat":"abc","lon":"-77.04"}]""")]
    [InlineData("""[{"lat":"95","lon":"-77.04"}]""")]
    [InlineData("no-json")]
    public async Task Nominatim_service_returns_null_for_invalid_or_empty_responses(string body)
    {
        var handlerStub = new StubHttpHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json")
        });
        using var http = new HttpClient(handlerStub) { BaseAddress = new Uri("https://geo.test/") };
        var service = new NominatimGeocodingService(http, new GeocodingOptions { Enabled = true });

        var point = await service.GeocodeAsync("Dirección inválida", CancellationToken.None);

        Assert.Null(point);
    }

    [Fact]
    public async Task Nominatim_service_returns_null_on_http_error()
    {
        var handlerStub = new StubHttpHandler(_ => new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));
        using var http = new HttpClient(handlerStub) { BaseAddress = new Uri("https://geo.test/") };
        var service = new NominatimGeocodingService(http, new GeocodingOptions { Enabled = true });

        var point = await service.GeocodeAsync("Av. Prueba 123", CancellationToken.None);

        Assert.Null(point);
    }

    private static HttpResponseMessage JsonResponse(string json) => new(HttpStatusCode.OK)
    {
        Content = new StringContent(json, Encoding.UTF8, "application/json")
    };

    private sealed class FakeGeocoder : IGeocodingService
    {
        public bool IsEnabled => true;
        public GeoPoint? Result { get; init; }
        public Exception? Exception { get; init; }
        public int Calls { get; private set; }
        public string? LastAddress { get; private set; }

        public Task<GeoPoint?> GeocodeAsync(string address, CancellationToken ct)
        {
            Calls++;
            LastAddress = address;
            if (Exception is not null)
                throw Exception;
            return Task.FromResult(Result);
        }
    }

    private sealed class StubHttpHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        public int Calls { get; private set; }
        public HttpRequestMessage? LastRequest { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Calls++;
            LastRequest = request;
            return Task.FromResult(respond(request));
        }
    }
}
