namespace TekniTek.Api.Domain.Entities;

public sealed class TechnicianCategory
{
    public Guid TechnicianId { get; set; }
    public int CategoryId { get; set; }
    public TechnicianProfile Technician { get; set; } = null!;
    public ServiceCategory Category { get; set; } = null!;
}
