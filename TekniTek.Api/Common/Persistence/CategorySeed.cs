using TekniTek.Api.Domain.Entities;

namespace TekniTek.Api.Common.Persistence;

internal static class CategorySeed
{
    public static readonly ServiceCategory[] All =
    [
        new() { Id = 1, Name = "Electricidad domiciliaria", IconName = "zap", Slug = "electricidad-domiciliaria", DisplayOrder = 1, IsActive = true },
        new() { Id = 2, Name = "Mantenimiento de computadoras", IconName = "monitor", Slug = "mantenimiento-computadoras", DisplayOrder = 2, IsActive = true },
        new() { Id = 3, Name = "Formateo e instalación de Windows", IconName = "hard-drive", Slug = "formateo-windows", DisplayOrder = 3, IsActive = true },
        new() { Id = 4, Name = "Instalación de programas y software", IconName = "download-cloud", Slug = "instalacion-software", DisplayOrder = 4, IsActive = true },
        new() { Id = 5, Name = "Reparación de laptops y PC", IconName = "cpu", Slug = "reparacion-laptops-pc", DisplayOrder = 5, IsActive = true },
        new() { Id = 6, Name = "Instalación de impresoras", IconName = "printer", Slug = "instalacion-impresoras", DisplayOrder = 6, IsActive = true },
        new() { Id = 7, Name = "Instalación de redes y WiFi", IconName = "wifi", Slug = "instalacion-redes-wifi", DisplayOrder = 7, IsActive = true },
        new() { Id = 8, Name = "Configuración de routers", IconName = "router", Slug = "configuracion-routers", DisplayOrder = 8, IsActive = true },
        new() { Id = 9, Name = "Mantenimiento de equipos electrónicos", IconName = "settings", Slug = "mantenimiento-electronico", DisplayOrder = 9, IsActive = true },
        new() { Id = 10, Name = "Instalación de cámaras de seguridad", IconName = "video", Slug = "camaras-seguridad", DisplayOrder = 10, IsActive = true },
        new() { Id = 11, Name = "Soporte técnico general", IconName = "wrench", Slug = "soporte-tecnico-general", DisplayOrder = 11, IsActive = true },
        new() { Id = 12, Name = "Otros servicios técnicos", IconName = "tool", Slug = "otros-servicios", DisplayOrder = 12, IsActive = true }
    ];
}
