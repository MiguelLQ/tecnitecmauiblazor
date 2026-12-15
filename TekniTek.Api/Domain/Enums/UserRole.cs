namespace TekniTek.Api.Domain.Enums;

using NpgsqlTypes;

public enum UserRole
{
    [PgName("Cliente")]
    Client,
    [PgName("Tecnico")]
    Technician,
    [PgName("Administrador")]
    Admin
}
