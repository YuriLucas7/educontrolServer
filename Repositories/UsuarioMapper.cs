using EduControl.Server.Models;
using Npgsql;

namespace EduControl.Server.Repositories;

internal static class UsuarioMapper
{
    public static Usuario Map(NpgsqlDataReader reader) => new()
    {
        Id = reader.GetGuid(0),
        Email = reader.GetString(1),
        Nome = reader.GetString(2),
        SenhaHash = reader.GetString(3),
        Cargo = Enum.Parse<CargoUsuario>(reader.GetString(4)),
        Sexo = reader.IsDBNull(5) ? null : reader.GetString(5),
        DataNascimento = reader.IsDBNull(6) ? null : reader.GetFieldValue<DateOnly>(6),
        Ativo = reader.GetBoolean(7),
        CriadoEm = reader.GetFieldValue<DateTimeOffset>(8)
    };
}
