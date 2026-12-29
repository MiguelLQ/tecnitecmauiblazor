namespace TekniTek.Api.Domain.Enums;

using NpgsqlTypes;

public enum PaymentStatus
{
    [PgName("Pending")]
    Pending,
    [PgName("ConfirmedByClient")]
    ConfirmedByClient,
    [PgName("ConfirmedByTechnician")]
    ConfirmedByTechnician,
    [PgName("Disputed")]
    Disputed
}
