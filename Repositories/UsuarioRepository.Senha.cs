using Npgsql;

namespace EduControl.Server.Repositories;

public sealed partial class UsuarioRepository
{
    public async Task<bool> AtualizarSenha(Guid id, string senhaHash, CancellationToken cancellationToken = default)
    {
        const string sql = """
            UPDATE
                usuarios
            SET
                senha_hash = @senhaHash
            WHERE
                id = @id;
            """;

        await using var connection = await database.OpenConnectionAsync(cancellationToken);
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("id", id);
        command.Parameters.AddWithValue("senhaHash", senhaHash);

        return await command.ExecuteNonQueryAsync(cancellationToken) > 0;
    }
}
