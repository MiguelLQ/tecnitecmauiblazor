# Estructura de la API de TekniTek

## Convenciones

- Los nombres de código y contratos HTTP se mantienen en inglés; la documentación del equipo está en español.
- Cada caso de uso vive en `TekniTek.Api/Features/<Area>/<UseCase>.cs` y reúne ruta Minimal API, validación y manejo de la operación.
- Entidades y enums están en `Domain`; contratos HTTP en `Contracts`; EF Core, migraciones y servicios de infraestructura en `Common`.
- La composición global se mantiene en `Program.cs` y `Common/Extensions`; cada área registra sus servicios y rutas en su funcionalidad.
- El cliente móvil consume HTTP y SignalR y no referencia el ensamblado backend.
- La especificación [complete-marketplace-api.md](features/complete-marketplace-api.md) define las rutas, roles, privacidad y reglas habilitadas.

## Estructura actual

```text
TekniTek.Api/
├── Program.cs
├── Contracts/
│   ├── AuthContracts.cs
│   ├── MarketplaceContracts.cs
│   ├── MarketplaceReadContracts.cs
│   └── Result.cs
├── Domain/
│   ├── Constants/AppRoles.cs
│   ├── Enums/
│   └── Entities/
├── Common/
│   ├── Exceptions/GlobalExceptionHandler.cs
│   ├── Extensions/
│   ├── Persistence/
│   │   ├── Configurations/
│   │   └── Migrations/
│   ├── Realtime/
│   ├── Security/
│   └── Storage/
│       ├── FileStorageService.cs
│       ├── CloudinaryStorageService.cs
│       └── ImageUploadValidator.cs
└── Features/
    ├── Auth/
    ├── Categories/
    ├── ClientDashboard/
    ├── TechnicianDashboard/
    ├── Requests/
    ├── Proposals/
    ├── Technicians/
    ├── Tracking/
    ├── Chat/
    └── Reviews/
```

Los detalles de arquitectura están en [architecture.md](../architecture.md), el contrato inicial de solicitudes en [mvp-foundation.md](features/mvp-foundation.md), los recorridos completos en [complete-marketplace-api.md](features/complete-marketplace-api.md) y la cobertura de pruebas en [testing.md](testing.md).

## Fuera del alcance actual

Pagos, cálculo de rutas, notificaciones push y administración de categorías requieren una especificación independiente antes de añadirse.

## Estado

- Las rutas habilitadas usan JWT y derivan el actor autenticado de sus claims.
- Las tablas y columnas PostgreSQL continúan mapeadas en español; DTOs y nombres C# permanecen en inglés.
- Las migraciones actualizan el esquema existente y `database/init.sql` conserva el esquema de base nueva.
- La lista excluye directorios generados `bin/` y `obj/`.
