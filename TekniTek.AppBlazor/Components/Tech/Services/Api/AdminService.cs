namespace TekniTek.AppBlazor.Components.Tech.Services.Api;

public sealed class AdminService(TekniTekApiClient api)
{
    public async Task<TechnicianAdminReportDto> GetReportAsync(CancellationToken ct = default) =>
        await api.GetAsync<TechnicianAdminReportDto>("api/admin/reports/technicians", ct)
        ?? throw new ApiException(0, "invalid_response", "El servidor devolvió una respuesta vacía.");

    public async Task<AdminTechnicianListDto> GetTechniciansAsync(int page = 1, CancellationToken ct = default) =>
        await api.GetAsync<AdminTechnicianListDto>($"api/admin/technicians?page={page}&pageSize=50", ct)
        ?? throw new ApiException(0, "invalid_response", "El servidor devolvió una respuesta vacía.");

    public async Task<IReadOnlyList<AdminCategoryDto>> GetCategoriesAsync(CancellationToken ct = default) =>
        await api.GetAsync<IReadOnlyList<AdminCategoryDto>>("api/admin/categories", ct)
        ?? throw new ApiException(0, "invalid_response", "El servidor devolvió una respuesta vacía.");

    public async Task<AdminAuditPageDto> GetAuditAsync(CancellationToken ct = default) =>
        await api.GetAsync<AdminAuditPageDto>("api/admin/audit-logs?page=1&pageSize=20", ct)
        ?? throw new ApiException(0, "invalid_response", "El servidor devolvió una respuesta vacía.");

    public async Task<AdminTechnicianDetailDto?> SetActiveAsync(Guid id, bool active, CancellationToken ct = default) =>
        await api.PatchAsync<SetTechnicianActiveDto, AdminTechnicianDetailDto>($"api/admin/technicians/{id:D}/status", new(active), ct);

    public async Task<AdminTechnicianDetailDto?> SetVerifiedAsync(Guid id, bool verified, CancellationToken ct = default) =>
        await api.PatchAsync<SetTechnicianVerifiedDto, AdminTechnicianDetailDto>($"api/admin/technicians/{id:D}/verification", new(verified), ct);
}
