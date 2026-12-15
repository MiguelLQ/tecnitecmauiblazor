namespace TekniTek.AppBlazor.Components.Tech.Services;

/// <summary>
/// Guarda si la experiencia activa es la del cliente o la del técnico.
/// Permite que pantallas compartidas (perfil público, seguimiento) sepan
/// a qué navegación y acciones volver.
/// </summary>
public class AppModeState
{
    public bool IsClient { get; private set; }

    public void SetClient(bool isClient) => IsClient = isClient;
}
