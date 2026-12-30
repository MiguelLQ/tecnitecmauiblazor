namespace TekniTek.AppBlazor.Components.Tech.Services.Api;

public sealed class AdminService(TekniTekApiClient api)
{
    public async Task<TechnicianAdminReportDto> GetReportAsync(CancellationToken ct = default) =>
        await api.GetAsync<TechnicianAdminReportDto>("api/admin/reports/technicians", ct)
        ?? throw new ApiException(0, "invalid_response", "El servidor devolvió una respuesta vacía.");

    public async Task<AdminTechnicianListDto> GetTechniciansAsync(
        int page = 1,
        int pageSize = 100,
        bool? active = null,
        bool topRated = false,
        CancellationToken ct = default) =>
        await api.GetAsync<AdminTechnicianListDto>(
            $"api/admin/technicians?page={page}&pageSize={pageSize}"
            + (active is bool value ? $"&active={value.ToString().ToLowerInvariant()}" : "")
            + (topRated ? "&topRated=true" : ""), ct)
        ?? throw new ApiException(0, "invalid_response", "El servidor devolvió una respuesta vacía.");

    public async Task<IReadOnlyList<AdminCategoryDto>> GetCategoriesAsync(CancellationToken ct = default) =>
        await api.GetAsync<IReadOnlyList<AdminCategoryDto>>("api/admin/categories", ct)
        ?? throw new ApiException(0, "invalid_response", "El servidor devolvió una respuesta vacía.");

    public async Task<AdminAuditPageDto> GetAuditAsync(string period = "day", CancellationToken ct = default) =>
        await api.GetAsync<AdminAuditPageDto>($"api/admin/audit-logs?page=1&pageSize=20&period={Uri.EscapeDataString(period)}", ct)
        ?? throw new ApiException(0, "invalid_response", "El servidor devolvió una respuesta vacía.");

    public async Task<AdminTechnicianDetailDto?> SetActiveAsync(Guid id, bool active, CancellationToken ct = default) =>
        await api.PatchAsync<SetTechnicianActiveDto, AdminTechnicianDetailDto>($"api/admin/technicians/{id:D}/status", new(active), ct);

    public async Task<AdminTechnicianDetailDto?> SetVerifiedAsync(Guid id, bool verified, CancellationToken ct = default) =>
        await api.PatchAsync<SetTechnicianVerifiedDto, AdminTechnicianDetailDto>($"api/admin/technicians/{id:D}/verification", new(verified), ct);

    public async Task<AdminTechnicianDetailDto> GetTechnicianAsync(Guid id, CancellationToken ct = default) =>
        await api.GetAsync<AdminTechnicianDetailDto>($"api/admin/technicians/{id:D}", ct)
        ?? throw new ApiException(0, "invalid_response", "El servidor devolvió una respuesta vacía.");

    public async Task<AdminTechnicianDetailDto> CreateTechnicianAsync(AdminCreateTechnicianDto request, CancellationToken ct = default) =>
        await api.PostAsync<AdminCreateTechnicianDto, AdminTechnicianDetailDto>("api/admin/technicians", request, ct)
        ?? throw new ApiException(0, "invalid_response", "El servidor devolvió una respuesta vacía.");

    public async Task<AdminTechnicianDetailDto> UpdateTechnicianAsync(Guid id, AdminUpdateTechnicianDto request, CancellationToken ct = default) =>
        await api.PutAsync<AdminUpdateTechnicianDto, AdminTechnicianDetailDto>($"api/admin/technicians/{id:D}", request, ct)
        ?? throw new ApiException(0, "invalid_response", "El servidor devolvió una respuesta vacía.");

    public Task<AdminCategoryDto?> CreateCategoryAsync(CreateAdminCategoryDto request, CancellationToken ct = default) =>
        api.PostAsync<CreateAdminCategoryDto, AdminCategoryDto>("api/admin/categories", request, ct);

    public Task<AdminCategoryDto?> UpdateCategoryAsync(int id, UpdateAdminCategoryDto request, CancellationToken ct = default) =>
        api.PutAsync<UpdateAdminCategoryDto, AdminCategoryDto>($"api/admin/categories/{id}", request, ct);

    public Task HideCategoryAsync(int id, CancellationToken ct = default) =>
        api.DeleteAsync($"api/admin/categories/{id}", ct);
}
