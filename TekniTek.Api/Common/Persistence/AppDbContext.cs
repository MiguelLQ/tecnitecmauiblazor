using Microsoft.EntityFrameworkCore;
using TekniTek.Api.Domain.Entities;
using TekniTek.Api.Domain.Enums;

namespace TekniTek.Api.Common.Persistence;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<TechnicianProfile> TechnicianProfiles => Set<TechnicianProfile>();
    public DbSet<ServiceCategory> ServiceCategories => Set<ServiceCategory>();
    public DbSet<TechnicianCategory> TechnicianCategories => Set<TechnicianCategory>();
    public DbSet<ServiceRequest> ServiceRequests => Set<ServiceRequest>();
    public DbSet<RequestPhoto> RequestPhotos => Set<RequestPhoto>();
    public DbSet<Proposal> Proposals => Set<Proposal>();
    public DbSet<Review> Reviews => Set<Review>();
    public DbSet<ChatMessage> ChatMessages => Set<ChatMessage>();
    public DbSet<ServiceStatusHistory> ServiceStatusHistory => Set<ServiceStatusHistory>();
    public DbSet<AdminAuditLog> AdminAuditLogs => Set<AdminAuditLog>();
    public DbSet<AuthToken> AuthTokens => Set<AuthToken>();
    public DbSet<ReviewReport> ReviewReports => Set<ReviewReport>();
    public DbSet<Notification> Notifications => Set<Notification>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) => ConfigureModel(modelBuilder);

    internal static void ConfigureModel(ModelBuilder modelBuilder)
    {
        modelBuilder.HasPostgresExtension("postgis");
        modelBuilder.HasPostgresExtension("pg_trgm");
        modelBuilder.HasPostgresEnum("rol_usuario", ["Cliente", "Tecnico", "Administrador"]);
        modelBuilder.HasPostgresEnum("turno_trabajo", ["Manana", "Tarde", "Noche", "DiaCompleto"]);
        modelBuilder.HasPostgresEnum("estado_solicitud", ["Solicitado", "Aceptado", "EnCamino", "EnAtencion", "Completado", "Cancelado"]);
        modelBuilder.HasPostgresEnum("estado_propuesta", ["Pendiente", "Aceptada", "Rechazada", "Retirada"]);
        modelBuilder.HasPostgresEnum("estado_pago", ["Pending", "ConfirmedByClient", "ConfirmedByTechnician", "Disputed"]);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
