using System.Text.Json;
using TekniTek.AppBlazor.Components.Tech.Models;

namespace TekniTek.AppBlazor.Components.Tech.Services.Api;

/// <summary>
/// Catálogo compartido de categorías de servicio. Carga GET /api/categories una vez
/// y lo cachea; propaga errores reales sin inventar categorías locales.
/// </summary>
public sealed class CategoryService
{
    private readonly TekniTekApiClient _api;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private IReadOnlyList<Category> _categories = [];
    private bool _isLoading;
    private bool _hasLoaded;
    private string? _error;

    public CategoryService(TekniTekApiClient api) => _api = api;

    public IReadOnlyList<Category> Categories => _categories;

    public bool IsLoading => _isLoading;

    public bool HasLoaded => _hasLoaded;

    public string? Error => _error;

    public event Action? Changed;

    public Task EnsureLoadedAsync(CancellationToken cancellationToken = default) =>
        _hasLoaded ? Task.CompletedTask : LoadAsync(force: false, cancellationToken);

    public Task ReloadAsync(CancellationToken cancellationToken = default) =>
        LoadAsync(force: true, cancellationToken);

    public Category? GetById(int id) => _categories.FirstOrDefault(category => category.Id == id);

    private async Task LoadAsync(bool force, CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            if (!force && _hasLoaded)
                return;

            _isLoading = true;
            _error = null;
            Notify();

            try
            {
                var dtos = await _api.GetAsync<List<ServiceCategoryDto>>("api/categories", cancellationToken)
                    ?? [];
                _categories = dtos.Select(Category.FromDto).ToList();
                _hasLoaded = true;
            }
            catch (ApiException ex)
            {
                _error = ex.StatusCode == 0
                    ? "No se pudo conectar con el servidor. Verifica tu conexión."
                    : "No se pudieron cargar las categorías de servicio.";
            }
            catch (JsonException)
            {
                _error = "El servidor devolvió un catálogo de categorías inválido.";
            }
            finally
            {
                _isLoading = false;
                Notify();
            }
        }
        finally
        {
            _gate.Release();
        }
    }

    private void Notify() => Changed?.Invoke();
}
