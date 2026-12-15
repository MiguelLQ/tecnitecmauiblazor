using TekniTek.AppBlazor.Components.Tech.Data;
using TekniTek.AppBlazor.Components.Tech.Models;

namespace TekniTek.AppBlazor.Components.Tech.Services;

/// <summary>
/// Estado compartido del prototipo del técnico. Vive en memoria durante
/// toda la sesión de la app (registrado como singleton).
/// </summary>
public class TechSession
{

    // ROL DEL USUARIO
    public bool IsTechnician { get; private set; } = false;

    public bool IsClient => !IsTechnician;

    public void SetRole(bool isTechnician)
    {
        IsTechnician = isTechnician;
    }

    // DATOS DEL TÉCNICO
    public Technician CurrentTechnician { get; } = TechData.Technicians[0];

    public bool IsAvailable { get; set; } = true;

    public List<ServiceRequest> Requests { get; } = TechData.CreateRequests();

    public List<ChatMessage> ChatMessages { get; } = TechData.CreateChat();

    public int TrackingStep { get; set; } = 2;

    public string TrackingRequestId { get; set; } = "req-101";

    public ServiceRequest GetRequest(string? id) =>
        Requests.FirstOrDefault(r => r.Id == id) ?? Requests[0];

    public Technician GetTechnician(string? id) =>
        TechData.Technicians.FirstOrDefault(t => t.Id == id) ?? TechData.Technicians[0];
}
