namespace TekniTek.AppBlazor.Components.Tech.Services.Api;

/// <summary>Error devuelto por la API o por la red, con el código estable del servidor.</summary>
public sealed class ApiException : Exception
{
    public ApiException(int statusCode, string? code, string message, Exception? innerException = null)
        : base(message, innerException)
    {
        StatusCode = statusCode;
        Code = code;
    }

    public int StatusCode { get; }

    public string? Code { get; }

    public bool IsUnauthorized => StatusCode is 401 or 403;
}
