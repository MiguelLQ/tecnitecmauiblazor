using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using TekniTek.Api.Common.Persistence;
using TekniTek.Api.Domain.Entities;
using TekniTek.Api.Domain.Enums;
using Xunit;

namespace TekniTek.Api.Tests;

public sealed class PersistenceSchemaTests
{
    [Fact]
    public void ModelUsesSpanishPostgresNamesAndTheUpdatedCategoryAndChatTypes()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql("Host=localhost;Database=teknitek;Username=test;Password=test", postgres =>
            {
                postgres.UseNetTopologySuite();
                postgres.MapEnum<UserRole>("rol_usuario");
                postgres.MapEnum<WorkShift>("turno_trabajo");
                postgres.MapEnum<RequestStatus>("estado_solicitud");
                postgres.MapEnum<ProposalStatus>("estado_propuesta");
            })
            .Options;

        using var db = new AppDbContext(options);
        var model = db.Model;
        var categoryTable = StoreObjectIdentifier.Table("categorias_servicio", null);
        var requestTable = StoreObjectIdentifier.Table("solicitudes_servicio", null);
        var messageTable = StoreObjectIdentifier.Table("mensajes_chat", null);
        var historyTable = StoreObjectIdentifier.Table("historial_estados_servicio", null);

        var category = model.FindEntityType(typeof(ServiceCategory))!;
        Assert.Equal("categorias_servicio", category.GetTableName());
        Assert.Equal("integer", category.FindProperty(nameof(ServiceCategory.Id))!.GetColumnType());

        var request = model.FindEntityType(typeof(ServiceRequest))!;
        Assert.False(request.FindProperty(nameof(ServiceRequest.ScheduledAt))!.IsNullable);
        Assert.Equal("categoria_id", request.FindProperty(nameof(ServiceRequest.CategoryId))!.GetColumnName(requestTable));
        Assert.Equal("estado_solicitud", request.FindProperty(nameof(ServiceRequest.Status))!.GetColumnType());

        var message = model.FindEntityType(typeof(ChatMessage))!;
        Assert.Equal("contenido", message.FindProperty(nameof(ChatMessage.Text))!.GetColumnName(messageTable));
        Assert.Equal("url_adjunto", message.FindProperty(nameof(ChatMessage.AttachmentUrl))!.GetColumnName(messageTable));
        Assert.Equal("leido", message.FindProperty(nameof(ChatMessage.IsRead))!.GetColumnName(messageTable));
        var history = model.FindEntityType(typeof(ServiceStatusHistory))!;
        Assert.Equal("estado", history.FindProperty(nameof(ServiceStatusHistory.Status))!.GetColumnName(historyTable));
        Assert.Equal("estado_solicitud", history.FindProperty(nameof(ServiceStatusHistory.Status))!.GetColumnType());

        Assert.Equal("orden_visualizacion", category.FindProperty(nameof(ServiceCategory.DisplayOrder))!.GetColumnName(categoryTable));
    }

    [Fact]
    public void Model_defines_hot_path_indexes()
    {
        using var db = TestSupport.CreateDb();
        var requestIndexes = db.Model.FindEntityType(typeof(ServiceRequest))!.GetIndexes()
            .Select(x => x.GetDatabaseName()).ToHashSet();
        var photoIndexes = db.Model.FindEntityType(typeof(RequestPhoto))!.GetIndexes()
            .Select(x => x.GetDatabaseName()).ToHashSet();
        var profileIndexes = db.Model.FindEntityType(typeof(TechnicianProfile))!.GetIndexes()
            .Select(x => x.GetDatabaseName()).ToHashSet();

        Assert.Contains("idx_fotos_solicitud_solicitud_fecha", photoIndexes);
        Assert.Contains("idx_solicitudes_tecnico_estado_fecha", requestIndexes);
        Assert.Contains("idx_solicitudes_abiertas_categoria_fecha", requestIndexes);
        Assert.Contains("idx_perfiles_tecnicos_ranking", profileIndexes);
    }
}
