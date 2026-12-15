namespace TekniTek.Api.Domain.Enums;

using NpgsqlTypes;

public enum RequestStatus
{
    [PgName("Solicitado")]
    Requested,
    [PgName("Aceptado")]
    Accepted,
    [PgName("EnCamino")]
    OnTheWay,
    [PgName("EnAtencion")]
    InProgress,
    [PgName("Completado")]
    Completed,
    [PgName("Cancelado")]
    Cancelled
}
