namespace TekniTek.Api.Domain.Enums;

using NpgsqlTypes;

public enum ProposalStatus
{
    [PgName("Pendiente")]
    Pending,
    [PgName("Aceptada")]
    Accepted,
    [PgName("Rechazada")]
    Rejected,
    [PgName("Retirada")]
    Withdrawn
}
