namespace TekniTek.Api.Domain.Entities;

public sealed class ServiceCategory
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public required string IconName { get; set; }
    public required string Slug { get; set; }
    public int DisplayOrder { get; set; }
    public bool IsActive { get; set; }
    public ICollection<TechnicianCategory> Technicians { get; set; } = new List<TechnicianCategory>();
}
