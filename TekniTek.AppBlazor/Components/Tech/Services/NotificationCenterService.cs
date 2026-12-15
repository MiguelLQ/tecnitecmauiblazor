using TekniTek.AppBlazor.Components.Tech.Models;

namespace TekniTek.AppBlazor.Components.Tech.Services;

public sealed class NotificationCenterService
{
    private readonly List<AppNotification> _clientNotifications =
    [
        new()
        {
            Id = "client-arrival",
            Title = "Ing. Marcos está en camino",
            Description = "Llega en aproximadamente 4 minutos a tu domicilio.",
            Time = "Hace 1 min",
            Icon = "navigation",
            Tone = "blue",
            TargetRoute = "/cliente/seguimiento"
        },
        new()
        {
            Id = "client-views",
            Title = "3 técnicos vieron tu solicitud",
            Description = "Laptop Dell no enciende tras corte de luz.",
            Time = "Hace 8 min",
            Icon = "eye",
            Tone = "green",
            TargetRoute = "/tecnico/tech-1"
        },
        new()
        {
            Id = "client-message",
            Title = "Nuevo mensaje de Ing. Marcos",
            Description = "\"Perfecto, estoy a 4 minutos de tu domicilio.\"",
            Time = "Hace 12 min",
            Icon = "message-square",
            Tone = "amber",
            TargetRoute = "/cliente/mensajes",
            IsRead = true
        }
    ];

    private readonly List<AppNotification> _technicianNotifications =
    [
        new()
        {
            Id = "tech-request",
            Title = "Nueva solicitud a 900 m de ti",
            Description = "Instalación de repetidor WiFi y cableado • $55",
            Time = "Hace 2 min",
            Icon = "zap",
            Tone = "blue",
            TargetRoute = "/solicitud/req-102"
        },
        new()
        {
            Id = "tech-arrival",
            Title = "Cliente esperando llegada",
            Description = "Carlos Mendoza • Laptop Dell (Av. Los Laureles)",
            Time = "Hace 5 min",
            Icon = "map-pin",
            Tone = "green",
            TargetRoute = "/trabajos"
        },
        new()
        {
            Id = "tech-payment",
            Title = "Pago acreditado: $40.00",
            Description = "Servicio de mantenimiento completado ayer.",
            Time = "Ayer",
            Icon = "wallet",
            Tone = "amber",
            TargetRoute = "/panel-tecnico",
            IsRead = true
        }
    ];

    public IReadOnlyList<AppNotification> GetNotifications(bool isClient) =>
        isClient ? _clientNotifications : _technicianNotifications;

    public int GetUnreadCount(bool isClient) =>
        GetNotifications(isClient).Count(notification => !notification.IsRead);

    public void MarkAllRead(bool isClient)
    {
        foreach (var notification in GetNotifications(isClient))
        {
            notification.IsRead = true;
        }
    }

    public AppNotification? MarkRead(bool isClient, string id)
    {
        var notification = GetNotifications(isClient)
            .FirstOrDefault(item => item.Id == id);

        if (notification is not null)
        {
            notification.IsRead = true;
        }

        return notification;
    }
}
