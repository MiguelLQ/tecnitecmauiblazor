using TekniTek.AppBlazor.Components.Tech.Data;
using TekniTek.AppBlazor.Components.Tech.Models;

namespace TekniTek.AppBlazor.Components.Tech.Services;

/// <summary>
/// Estado del cliente del prototipo. Comparte las solicitudes y el chat con
/// <see cref="TechSession"/> para que al publicar un problema también aparezca
/// en las oportunidades del técnico.
/// </summary>
public class ClientSession
{
    private static readonly string[] SamplePhotos =
    {
        "https://images.unsplash.com/photo-1597872200969-2b65d56bd16b?auto=format&fit=crop&w=400&q=80",
        "https://images.unsplash.com/photo-1544197150-b99a580bb7a8?auto=format&fit=crop&w=400&q=80",
        "https://images.unsplash.com/photo-1621905251189-08b45d6a269e?auto=format&fit=crop&w=400&q=80"
    };

    private readonly TechSession _tech;

    public ClientSession(TechSession tech) => _tech = tech;

    public string Name { get; set; } = "Carlos Mendoza";

    public string Email { get; set; } = "carlos.mendoza@correo.com";

    public string Phone { get; set; } = "+51 987 654 321";

    public string Avatar =>
        "https://images.unsplash.com/photo-1535713875002-d1d0cf377fde?auto=format&fit=crop&w=150&q=80";

    public string Location
    {
        get => Address;
        set => Address = value;
    }

    public string SearchQuery { get; set; } = string.Empty;

    public string ActiveRequestId { get; set; } = "req-101";

    public ServiceRequest ActiveRequest => _tech.GetRequest(ActiveRequestId);

    public List<ServiceRequest> Requests => _tech.Requests;

    public List<ChatMessage> ChatMessages => _tech.ChatMessages;

    public int TrackingStep
    {
        get => _tech.TrackingStep;
        set => _tech.TrackingStep = value;
    }

    // Borrador del formulario "Publicar un problema".
    public int CategoryId { get; set; } = 5;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Address { get; set; } = "Av. Los Laureles 450, Dpto 302";
    public string Date { get; set; } = "Hoy, 4:30 PM";
    public string Budget { get; set; } = "50";
    public List<string> Photos { get; } =
    [
        "https://images.unsplash.com/photo-1588872657578-7efd1f1555ed?auto=format&fit=crop&w=400&q=80"
    ];

    public void AddSamplePhoto()
    {
        Photos.Add(SamplePhotos[Photos.Count % SamplePhotos.Length]);
    }

    public void RemovePhoto(int index)
    {
        if (index >= 0 && index < Photos.Count)
        {
            Photos.RemoveAt(index);
        }
    }

    public ServiceRequest Publish()
    {
        var category = TechData.Categories.FirstOrDefault(c => c.Id == CategoryId)
            ?? TechData.Categories[4];

        var created = new ServiceRequest
        {
            Id = "req-" + Random.Shared.Next(200, 900),
            Title = string.IsNullOrWhiteSpace(Title)
                ? "Revisión técnica urgente de equipo"
                : Title.Trim(),
            Category = category.Name,
            CategoryId = category.Id,
            Description = string.IsNullOrWhiteSpace(Description)
                ? "Solicito diagnóstico y reparación presencial en mi domicilio según horario indicado."
                : Description.Trim(),
            ClientName = Name,
            ClientAvatar = Avatar,
            Location = Address,
            Distance = "0.9 km",
            DistanceNum = 0.9,
            Budget = int.TryParse(Budget, out var budget) ? budget : 50,
            Date = Date,
            Status = "Abierta",
            ProposalsCount = 0,
            Applied = false,
            Photos = Photos.Count > 0
                ? new List<string>(Photos)
                : new List<string> { "https://images.unsplash.com/photo-1588872657578-7efd1f1555ed?auto=format&fit=crop&w=400&q=80" },
            Conditions = "Atención presencial en domicilio. Se requiere puntualidad."
        };

        _tech.Requests.Insert(0, created);
        ActiveRequestId = created.Id;
        _tech.TrackingRequestId = created.Id;
        return created;
    }
}
