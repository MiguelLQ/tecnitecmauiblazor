using NpgsqlTypes;

namespace TekniTek.Api.Domain.Enums;

public enum WorkShift
{
    [PgName("Manana")]
    Morning,
    [PgName("Tarde")]
    Afternoon,
    [PgName("Noche")]
    Evening,
    [PgName("DiaCompleto")]
    FullDay
}
