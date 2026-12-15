namespace TekniTek.AppBlazor.Components.Tech.Services.Api;

// Espejo local de los contratos HTTP de autenticación. El frontend no referencia TekniTek.Api.
public sealed record AuthUser(Guid Id, string FullName, string Email, string Role);

public sealed record AuthResponse(string AccessToken, DateTimeOffset ExpiresAt, AuthUser User);
