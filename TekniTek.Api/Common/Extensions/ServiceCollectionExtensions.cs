using System.Text;
using System.Security.Claims;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Http.Features;
using System.Threading.RateLimiting;
using Microsoft.IdentityModel.Tokens;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using TekniTek.Api.Common.Exceptions;
using TekniTek.Api.Common.Geocoding;
using TekniTek.Api.Common.Persistence;
using TekniTek.Api.Common.Realtime;
using TekniTek.Api.Common.Security;
using TekniTek.Api.Common.Storage;
using TekniTek.Api.Domain.Constants;
using TekniTek.Api.Domain.Enums;
using TekniTek.Api.Features.Categories;
using TekniTek.Api.Features.Chat;
using TekniTek.Api.Features.ClientDashboard;
using TekniTek.Api.Features.Proposals;
using TekniTek.Api.Features.Requests;
using TekniTek.Api.Features.Auth;
using TekniTek.Api.Features.Admin;
using TekniTek.Api.Features.Reviews;
using TekniTek.Api.Features.Technicians;
using TekniTek.Api.Features.TechnicianDashboard;
using TekniTek.Api.Features.Tracking;
using TekniTek.Api.Features.Notifications;

namespace TekniTek.Api.Common.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddTekniTekServices(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("TekniTek")
            ?? Environment.GetEnvironmentVariable("TEKNITEK_DB");
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new InvalidOperationException("Configure ConnectionStrings:TekniTek or the TEKNITEK_DB environment variable.");
        connectionString = NormalizePostgresConnectionString(connectionString);

        var dataSourceBuilder = new NpgsqlDataSourceBuilder(connectionString);
        dataSourceBuilder.UseNetTopologySuite();
        dataSourceBuilder.MapEnum<UserRole>("rol_usuario");
        dataSourceBuilder.MapEnum<WorkShift>("turno_trabajo");
        dataSourceBuilder.MapEnum<RequestStatus>("estado_solicitud");
        dataSourceBuilder.MapEnum<ProposalStatus>("estado_propuesta");
        dataSourceBuilder.MapEnum<PaymentStatus>("estado_pago");
        var dataSource = dataSourceBuilder.Build();
        services.AddSingleton(dataSource);
        services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql(dataSource, postgres =>
            {
                postgres.UseNetTopologySuite();
                postgres.MapEnum<UserRole>("rol_usuario");
                postgres.MapEnum<WorkShift>("turno_trabajo");
                postgres.MapEnum<RequestStatus>("estado_solicitud");
                postgres.MapEnum<ProposalStatus>("estado_propuesta");
                postgres.MapEnum<PaymentStatus>("estado_pago");
            }));
        services.AddSignalR();
        services.AddMemoryCache();
        services.AddProblemDetails();
        services.AddExceptionHandler<GlobalExceptionHandler>();
        services.AddHttpContextAccessor();
        services.AddScoped<CurrentUser>();
        services.AddSingleton<PasswordHasher>();
        services.AddScoped<AdminProvisioningService>();
        services.AddScoped<AuthTokenService>();
        services.AddSingleton<IAuthEmailSender, SmtpAuthEmailSender>();
        var hasCloudinary = !string.IsNullOrWhiteSpace(configuration["Cloudinary:CloudName"])
            && !string.IsNullOrWhiteSpace(configuration["Cloudinary:ApiKey"])
            && !string.IsNullOrWhiteSpace(configuration["Cloudinary:ApiSecret"]);
        if (hasCloudinary)
            services.AddSingleton<IFileStorageService, CloudinaryStorageService>();
        else
            services.AddSingleton<IFileStorageService, FileStorageService>();

        var geocodingOptions = configuration.GetSection("Geocoding").Get<GeocodingOptions>() ?? new GeocodingOptions();
        services.AddSingleton(geocodingOptions);
        if (geocodingOptions.Enabled)
        {
            services.AddHttpClient<IGeocodingService, NominatimGeocodingService>(client =>
            {
                var baseUrl = string.IsNullOrWhiteSpace(geocodingOptions.BaseUrl)
                    ? "https://nominatim.openstreetmap.org"
                    : geocodingOptions.BaseUrl;
                client.BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/");
                client.Timeout = TimeSpan.FromSeconds(Math.Clamp(geocodingOptions.TimeoutSeconds, 1, 30));
                client.DefaultRequestHeaders.UserAgent.ParseAdd(
                    string.IsNullOrWhiteSpace(geocodingOptions.UserAgent) ? "TekniTek/1.0" : geocodingOptions.UserAgent);
                client.DefaultRequestHeaders.Accept.ParseAdd("application/json");
            });
        }
        else
        {
            services.AddSingleton<IGeocodingService, NullGeocodingService>();
        }

        var jwtOptions = configuration.GetSection("Jwt").Get<JwtOptions>()
            ?? throw new InvalidOperationException("Configure the Jwt section.");
        if (string.IsNullOrWhiteSpace(jwtOptions.Issuer)
            || string.IsNullOrWhiteSpace(jwtOptions.Audience)
            || Encoding.UTF8.GetByteCount(jwtOptions.SigningKey) < 32)
            throw new InvalidOperationException("Configure Jwt:Issuer, Jwt:Audience, and a Jwt:SigningKey of at least 32 bytes.");

        services.AddSingleton(jwtOptions);
        services.AddSingleton<JwtProvider>();
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwtOptions.Issuer,
                    ValidateAudience = true,
                    ValidAudience = jwtOptions.Audience,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.SigningKey)),
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromSeconds(30),
                    NameClaimType = System.Security.Claims.ClaimTypes.Name,
                    RoleClaimType = System.Security.Claims.ClaimTypes.Role
                };
                options.Events = new JwtBearerEvents
                {
                    OnTokenValidated = async context =>
                    {
                        var userIdRaw = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier)
                            ?? context.Principal?.FindFirstValue(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub);
                        var jti = context.Principal?.FindFirstValue(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Jti)
                            ?? context.Principal?.FindFirstValue("jti");
                        if (!Guid.TryParse(userIdRaw, out var userId) || string.IsNullOrWhiteSpace(jti))
                        {
                            context.Fail("Invalid token.");
                            return;
                        }

                        DateTimeOffset? issuedAt = null;
                        var issuedMsRaw = context.Principal?.FindFirstValue(JwtProvider.IssuedAtMsClaim);
                        if (long.TryParse(issuedMsRaw, out var issuedMs))
                            issuedAt = DateTimeOffset.FromUnixTimeMilliseconds(issuedMs);
                        else
                        {
                            var issuedSecondsRaw = context.Principal?.FindFirstValue(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Iat);
                            if (long.TryParse(issuedSecondsRaw, out var issuedSeconds))
                                issuedAt = DateTimeOffset.FromUnixTimeSeconds(issuedSeconds);
                        }

                        var tokenService = context.HttpContext.RequestServices.GetRequiredService<AuthTokenService>();
                        if (!await tokenService.IsSessionValidAsync(userId, jti, issuedAt, context.HttpContext.RequestAborted))
                            context.Fail("Token revoked or account inactive.");
                    },
                    OnMessageReceived = context =>
                    {
                        var token = context.Request.Query["access_token"];
                        if (!string.IsNullOrEmpty(token)
                            && (context.HttpContext.Request.Path.StartsWithSegments("/hubs/chat")
                                || context.HttpContext.Request.Path.StartsWithSegments("/hubs/tracking")))
                            context.Token = token;
                        return Task.CompletedTask;
                    }
                };
            });
        // Los nombres de política deben coincidir con ClaimTypes.Role del JWT, que usa
        // UserRole.ToString() ("Client"/"Technician"), no con los valores en español de
        // AppRoles persistidos en PostgreSQL.
        services.AddAuthorizationBuilder()
            .AddPolicy("Client", policy => policy.RequireRole(nameof(UserRole.Client)))
            .AddPolicy("Technician", policy => policy.RequireRole(nameof(UserRole.Technician)))
            .AddPolicy("Admin", policy => policy.RequireRole(nameof(UserRole.Admin)));
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy("auth", context => RateLimitPartition.GetFixedWindowLimiter(
                context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 10,
                    Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0
                }));
        });
        services.ConfigureHttpJsonOptions(options =>
            options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
        services.Configure<FormOptions>(options =>
            options.MultipartBodyLengthLimit = 5 * 1024 * 1024 + 64 * 1024);
        services.AddScoped<IMarketplaceNotifier, SignalRMarketplaceNotifier>();
        services.AddScoped<NotificationService>();
        services.AddAuthFeatures();
        services.AddAdminFeatures();
        services.AddCategoryFeatures();
        services.AddClientDashboardFeatures();
        services.AddTechnicianDashboardFeatures();
        services.AddTechnicianFeatures();
        services.AddRequestFeatures();
        services.AddProposalFeatures();
        services.AddReviewFeatures();
        services.AddChatFeatures();
        services.AddUpdateLocationFeatures();
        services.AddUpdateServiceStatusFeatures();
        services.AddConfirmServiceCompletionFeatures();
        return services;
    }

    private static string NormalizePostgresConnectionString(string value)
    {
        if (!Uri.TryCreate(value.Trim(), UriKind.Absolute, out var uri)
            || uri.Scheme is not ("postgresql" or "postgres"))
            return value;

        var credentials = uri.UserInfo.Split(':', 2);
        if (credentials.Length != 2 || string.IsNullOrWhiteSpace(uri.Host))
            throw new InvalidOperationException("The PostgreSQL URI must include username and password.");

        var sslMode = SslMode.Require;
        var channelBinding = ChannelBinding.Require;
        foreach (var item in uri.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var pair = item.Split('=', 2);
            var key = Uri.UnescapeDataString(pair[0]).ToLowerInvariant();
            var rawValue = pair.Length == 2 ? Uri.UnescapeDataString(pair[1]) : string.Empty;
            if (key == "sslmode" && Enum.TryParse<SslMode>(rawValue, true, out var parsedSslMode))
                sslMode = parsedSslMode;
            else if (key == "channel_binding" && Enum.TryParse<ChannelBinding>(rawValue, true, out var parsedChannelBinding))
                channelBinding = parsedChannelBinding;
        }

        var builder = new NpgsqlConnectionStringBuilder
        {
            Host = uri.Host,
            Port = uri.IsDefaultPort ? 5432 : uri.Port,
            Database = Uri.UnescapeDataString(uri.AbsolutePath.Trim('/')),
            Username = Uri.UnescapeDataString(credentials[0]),
            Password = Uri.UnescapeDataString(credentials[1]),
            SslMode = sslMode,
            ChannelBinding = channelBinding
        };
        return builder.ConnectionString;
    }
}
