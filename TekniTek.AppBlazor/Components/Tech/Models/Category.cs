using TekniTek.AppBlazor.Components.Tech.Services.Api;

namespace TekniTek.AppBlazor.Components.Tech.Models;

public class Category
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Short { get; init; } = string.Empty;
    public string Icon { get; init; } = string.Empty;
    public string Tone { get; init; } = "slate";

    /// <summary>
    /// Construye la vista de UI a partir del contrato HTTP. El nombre y el icono
    /// vienen de la API; abreviatura y tono son solo presentación local.
    /// </summary>
    public static Category FromDto(ServiceCategoryDto dto)
    {
        var (shortName, tone) = dto.Id switch
        {
            1 => ("Electricidad", "amber"),
            2 => ("Mantenimiento PC", "blue"),
            3 => ("Windows / OS", "indigo"),
            4 => ("Software", "sky"),
            5 => ("Reparación Laptop", "violet"),
            6 => ("Impresoras", "teal"),
            7 => ("Redes y WiFi", "emerald"),
            8 => ("Routers", "cyan"),
            9 => ("Electrónica", "orange"),
            10 => ("Cámaras CCTV", "rose"),
            11 => ("Soporte General", "blue"),
            12 => ("Otros Servicios", "slate"),
            _ => (dto.Name, "slate")
        };

        return new Category
        {
            Id = dto.Id,
            Name = dto.Name,
            Short = shortName,
            Icon = dto.IconName,
            Tone = tone
        };
    }
}
