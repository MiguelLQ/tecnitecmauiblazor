using TekniTek.AppBlazor.Components.Tech.Models;

namespace TekniTek.AppBlazor.Components.Tech.Data;

/// <summary>
/// Datos hardcodeados del prototipo. Toda la información vive en memoria:
/// no hay API ni persistencia todavía.
/// </summary>
public static class TechData
{
    public static IReadOnlyList<Category> Categories { get; } = new List<Category>
    {
        new() { Id = 1, Name = "Electricidad domiciliaria", Short = "Electricidad", Icon = "zap", Tone = "amber" },
        new() { Id = 2, Name = "Mantenimiento de computadoras", Short = "Mantenimiento PC", Icon = "cpu", Tone = "blue" },
        new() { Id = 3, Name = "Formateo e instalación de Windows", Short = "Windows / OS", Icon = "disc", Tone = "indigo" },
        new() { Id = 4, Name = "Instalación de programas y software", Short = "Software", Icon = "layers", Tone = "sky" },
        new() { Id = 5, Name = "Reparación de laptops y PC", Short = "Reparación Laptop", Icon = "laptop", Tone = "violet" },
        new() { Id = 6, Name = "Instalación de impresoras", Short = "Impresoras", Icon = "printer", Tone = "teal" },
        new() { Id = 7, Name = "Instalación de redes y WiFi", Short = "Redes y WiFi", Icon = "wifi", Tone = "emerald" },
        new() { Id = 8, Name = "Configuración de routers", Short = "Routers", Icon = "router", Tone = "cyan" },
        new() { Id = 9, Name = "Mantenimiento de equipos electrónicos", Short = "Electrónica", Icon = "circuit-board", Tone = "orange" },
        new() { Id = 10, Name = "Instalación de cámaras de seguridad", Short = "Cámaras CCTV", Icon = "cctv", Tone = "rose" },
        new() { Id = 11, Name = "Soporte técnico general", Short = "Soporte General", Icon = "life-buoy", Tone = "blue" },
        new() { Id = 12, Name = "Otros servicios técnicos", Short = "Otros Servicios", Icon = "wrench", Tone = "slate" }
    };

    public static IReadOnlyList<Technician> Technicians { get; } = new List<Technician>
    {
        new()
        {
            Id = "tech-1",
            Name = "Ing. Marcos Mendoza",
            Email = "marcos.mendoza@teknitek.com",
            Phone = "+51 983 412 890",
            Role = "Especialista en Redes, Laptops y Soporte IT",
            Avatar = "https://images.unsplash.com/photo-1560250097-0b93528c311a?auto=format&fit=crop&w=256&q=80",
            Rating = 4.9,
            ReviewsCount = 128,
            JobsCompleted = 142,
            Experience = "7 años de exp.",
            ExperienceYears = 7,
            Distance = "850 m",
            HourlyRate = "$35",
            HourlyRateNum = 35,
            Verified = true,
            Available = true,
            CoverageZone = "Andahuaylas Centro y San Jerónimo",
            CoverageRadiusKm = 10,
            ScheduleDays = new List<string> { "Lun", "Mar", "Mié", "Jue", "Vie", "Sáb" },
            ScheduleShifts = new List<string> { "Mañana", "Tarde" },
            Specialties = new List<string>
            {
                "Reparación de laptops y PC",
                "Instalación de redes y WiFi",
                "Formateo e instalación de Windows",
                "Configuración de routers"
            },
            Bio = "Ingeniero de Sistemas certificado con 7 años brindando soporte técnico presencial a hogares y oficinas. Diagnóstico preciso, repuestos originales y garantía escrita en cada visita.",
            Reviews = new List<Review>
            {
                new() { Client = "Valeria Gómez", Rating = 5, Date = "Hace 2 días", Comment = "Llegó súper puntual, revivió mi laptop y dejó el WiFi volando en toda la casa." },
                new() { Client = "Andrés Salazar", Rating = 5, Date = "Hace 1 semana", Comment = "Muy profesional, explicó todo el problema antes de cobrar. 100% recomendado." }
            }
        },
        new()
        {
            Id = "tech-2",
            Name = "Téc. Sofía Paredes",
            Email = "sofia.paredes@teknitek.com",
            Phone = "+51 974 220 115",
            Role = "Electricidad Domiciliaria y Cámaras CCTV",
            Avatar = "https://images.unsplash.com/photo-1573496359142-b8d87734a5a2?auto=format&fit=crop&w=256&q=80",
            Rating = 4.95,
            ReviewsCount = 94,
            JobsCompleted = 110,
            Experience = "6 años de exp.",
            ExperienceYears = 6,
            Distance = "1.4 km",
            HourlyRate = "$40",
            HourlyRateNum = 40,
            Verified = true,
            Available = true,
            CoverageZone = "Todo el valle",
            CoverageRadiusKm = 15,
            ScheduleDays = new List<string> { "Lun", "Mar", "Mié", "Jue", "Vie" },
            ScheduleShifts = new List<string> { "Mañana", "Tarde" },
            Specialties = new List<string>
            {
                "Electricidad domiciliaria",
                "Instalación de cámaras de seguridad",
                "Mantenimiento de equipos electrónicos"
            },
            Bio = "Técnica electricista certificada especialista en tableros residenciales, detección de cortocircuitos e instalación de sistemas de videovigilancia inteligentes.",
            Reviews = new List<Review>
            {
                new() { Client = "Carlos Ruiz", Rating = 5, Date = "Ayer", Comment = "Instaló 4 cámaras con acceso desde el celular en menos de 3 horas. Impecable." }
            }
        },
        new()
        {
            Id = "tech-3",
            Name = "Diego Villalobos",
            Email = "diego.v@teknitek.com",
            Phone = "+51 961 884 302",
            Role = "Soporte PC, Impresoras y Software",
            Avatar = "https://images.unsplash.com/photo-1507003211169-0a1dd7228f2d?auto=format&fit=crop&w=256&q=80",
            Rating = 4.8,
            ReviewsCount = 76,
            JobsCompleted = 89,
            Experience = "5 años de exp.",
            ExperienceYears = 5,
            Distance = "2.1 km",
            HourlyRate = "$28",
            HourlyRateNum = 28,
            Verified = true,
            Available = true,
            CoverageZone = "Centro y Talavera",
            CoverageRadiusKm = 8,
            ScheduleDays = new List<string> { "Mar", "Mié", "Jue", "Vie", "Sáb", "Dom" },
            ScheduleShifts = new List<string> { "Tarde", "Noche" },
            Specialties = new List<string>
            {
                "Mantenimiento de computadoras",
                "Instalación de impresoras",
                "Instalación de programas y software"
            },
            Bio = "Especialista en optimización de equipos lentos, configuración de impresoras en red y paquetes de software profesional.",
            Reviews = new List<Review>
            {
                new() { Client = "Lucía Fernández", Rating = 5, Date = "Hace 4 días", Comment = "Configuró nuestra impresora Epson inalámbrica que nadie podía conectar." }
            }
        }
    };

    public static List<ServiceRequest> CreateRequests() => new()
    {
        new ServiceRequest
        {
            Id = "req-101",
            Title = "Laptop Dell no enciende tras corte de luz",
            Category = "Reparación de laptops y PC",
            CategoryId = 5,
            Description = "Anoche hubo un bajón de voltaje y mi laptop Dell Inspiron dejó de dar imagen. El cargador sí enciende su luz verde, pero al presionar el botón no arranca.",
            ClientName = "Carlos Mendoza",
            ClientAvatar = "https://images.unsplash.com/photo-1535713875002-d1d0cf377fde?auto=format&fit=crop&w=150&q=80",
            Location = "Av. Los Laureles 450, Dpto 302",
            Distance = "1.2 km",
            DistanceNum = 1.2,
            Budget = 45,
            Date = "Hoy, 3:00 PM",
            Status = "En camino",
            ProposalsCount = 3,
            Applied = false,
            Photos = new List<string>
            {
                "https://images.unsplash.com/photo-1588872657578-7efd1f1555ed?auto=format&fit=crop&w=500&q=80",
                "https://images.unsplash.com/photo-1597872200969-2b65d56bd16b?auto=format&fit=crop&w=500&q=80"
            },
            Conditions = "Se requiere revisión a domicilio con herramientas de diagnóstico. Contamos con mesa de trabajo iluminada."
        },
        new ServiceRequest
        {
            Id = "req-102",
            Title = "Instalación de repetidor WiFi y cableado en 2do piso",
            Category = "Instalación de redes y WiFi",
            CategoryId = 7,
            Description = "La señal del router principal no llega bien al estudio del segundo piso. Ya compré un router TP-Link Archer y necesito configurarlo como punto de acceso.",
            ClientName = "Mariana Torres",
            ClientAvatar = "https://images.unsplash.com/photo-1494790108377-be9c29b29330?auto=format&fit=crop&w=150&q=80",
            Location = "Calle Las Begonias 189",
            Distance = "1.8 km",
            DistanceNum = 1.8,
            Budget = 55,
            Date = "Hoy, 5:30 PM",
            Status = "Abierta",
            ProposalsCount = 2,
            Applied = false,
            Photos = new List<string>
            {
                "https://images.unsplash.com/photo-1544197150-b99a580bb7a8?auto=format&fit=crop&w=500&q=80"
            },
            Conditions = "Traer crimpeadora y conectores RJ45 por si se requiere extender 10 metros de cable UTP Cat6."
        },
        new ServiceRequest
        {
            Id = "req-103",
            Title = "Cortocircuito en llave térmica de cocina",
            Category = "Electricidad domiciliaria",
            CategoryId = 1,
            Description = "Al conectar el horno microondas salta la llave diferencial del tablero general. Necesito revisión urgente del circuito y cambio de tomacorriente.",
            ClientName = "Roberto Gómez",
            ClientAvatar = "https://images.unsplash.com/photo-1500648767791-00dcc994a43e?auto=format&fit=crop&w=150&q=80",
            Location = "Jr. San Martín 820",
            Distance = "3.4 km",
            DistanceNum = 3.4,
            Budget = 60,
            Date = "Mañana, 10:00 AM",
            Status = "Abierta",
            ProposalsCount = 4,
            Applied = false,
            Photos = new List<string>
            {
                "https://images.unsplash.com/photo-1621905251189-08b45d6a269e?auto=format&fit=crop&w=500&q=80"
            },
            Conditions = "Acceso directo al tablero eléctrico principal."
        },
        new ServiceRequest
        {
            Id = "req-104",
            Title = "Formateo Windows 11 Pro + Office y respaldo",
            Category = "Formateo e instalación de Windows",
            CategoryId = 3,
            Description = "Mi PC de escritorio está muy lenta y con virus. Necesito respaldar 40GB de documentos, formatear e instalar Windows 11 con drivers y Office.",
            ClientName = "Elena Vargas",
            ClientAvatar = "https://images.unsplash.com/photo-1438761681033-6461ffad8d80?auto=format&fit=crop&w=150&q=80",
            Location = "Urb. El Bosque Mz C Lt 12",
            Distance = "4.1 km",
            DistanceNum = 4.1,
            Budget = 35,
            Date = "Mañana, 2:00 PM",
            Status = "Abierta",
            ProposalsCount = 1,
            Applied = false,
            Photos = new List<string>
            {
                "https://images.unsplash.com/photo-1517694712202-14dd9538aa97?auto=format&fit=crop&w=500&q=80"
            },
            Conditions = "Dispongo de disco externo para guardar el respaldo temporal."
        }
    };

    public static List<ChatMessage> CreateChat() => new()
    {
        new() { Sender = "tech", Text = "¡Hola! Ya revisé las fotos de tu laptop Dell. Llevo multímetro y cargador de prueba.", Time = "14:42" },
        new() { Sender = "client", Text = "Genial Ing. Marcos, te espero en portería. El ascensor funciona normal.", Time = "14:44" },
        new() { Sender = "tech", Text = "Perfecto, estoy a 4 minutos de tu domicilio.", Time = "14:46" }
    };
}
