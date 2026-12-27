namespace TekniTek.Api.Contracts;

public sealed record AdminCategoryResponse(
    int Id,
    string Name,
    string IconName,
    string Slug,
    int DisplayOrder,
    bool IsActive,
    int TechnicianCount);

public sealed record CreateServiceCategoryRequest
{
    public required string Name { get; init; }
    public required string IconName { get; init; }
    public string? Slug { get; init; }
    public int DisplayOrder { get; init; }
}

public sealed record UpdateServiceCategoryRequest
{
    public required string Name { get; init; }
    public required string IconName { get; init; }
    public string? Slug { get; init; }
    public int DisplayOrder { get; init; }
    public bool IsActive { get; init; }
}
