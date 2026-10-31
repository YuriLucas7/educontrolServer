using EduControl.Server.Data;
using EduControl.Server.Models;
using Npgsql;

namespace EduControl.Server.Repositories;

public sealed class UsuarioRepository(Database database)
{
    public async Task<Usuario?> ObterPorEmail(string email, CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT
                id,
                email,
                nome,
                senha_hash,
                cargo,
                sexo,
                data_nascimento,
                ativo,
                criado_em
            FROM
                usuarios
            WHERE
                lower(email) = lower(@email);
            """;

        await using var connection = await database.OpenConnectionAsync(cancellationToken);

        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("email", email);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);

        return await reader.ReadAsync(cancellationToken) ? Map(reader) : null;
    }

    public async Task<Usuario?> Obter(Guid id, CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT
                id,
                email,
                nome,
                senha_hash,
                cargo,
                sexo,
                data_nascimento,
                ativo,
                criado_em
            FROM
                usuarios
            WHERE
                id = @id;
            """;

        await using var connection = await database.OpenConnectionAsync(cancellationToken);

        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("id", id);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);

        return await reader.ReadAsync(cancellationToken) ? Map(reader) : null;
    }

    public async Task<List<Usuario>> Listar(CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT
                id,
                email,
                nome,
                senha_hash,
                cargo,
                sexo,
                data_nascimento,
                ativo,
                criado_em
            FROM
                usuarios
            ORDER BY
                nome;
            """;
        var result = new List<Usuario>();

        await using var connection = await database.OpenConnectionAsync(cancellationToken);

        await using var command = new NpgsqlCommand(sql, connection);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);

        while (await reader.ReadAsync(cancellationToken)) result.Add(Map(reader));

        return result;
    }

    public async Task<IReadOnlyList<string>> ObterTurmas(Guid usuarioId, CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT
                t.nome
            FROM
                usuario_turmas AS ut
            INNER JOIN
                turmas AS t ON t.id = ut.turma_id
            WHERE
                ut.usuario_id = @usuarioId
                AND t.ativa = true
            ORDER BY
                t.nome;
            """;
        var result = new List<string>();

        await using var connection = await database.OpenConnectionAsync(cancellationToken);

        await using var command = new NpgsqlCommand(sql, connection);

        command.Parameters.AddWithValue("usuarioId", usuarioId);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);

        while (await reader.ReadAsync(cancellationToken)) result.Add(reader.GetString(0));

        return result;
    }

    public async Task<IReadOnlySet<Guid>> ObterTurmaIds(Guid usuarioId, CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT
                turma_id
            FROM
                usuario_turmas
            WHERE
                usuario_id = @usuarioId;
            """;
        var result = new HashSet<Guid>();

        await using var connection = await database.OpenConnectionAsync(cancellationToken);

        await using var command = new NpgsqlCommand(sql, connection);

        command.Parameters.AddWithValue("usuarioId", usuarioId);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);

        while (await reader.ReadAsync(cancellationToken)) result.Add(reader.GetGuid(0));

        return result;
    }

    public async Task<Guid> Criar(Usuario usuario, IReadOnlyList<Guid> turmaIds, CancellationToken cancellationToken = default)
    {
        const string sql = """
            INSERT INTO usuarios
            (
                id,
                email,
                nome,
                senha_hash,
                cargo,
                ativo
            )
            VALUES
            (
                @id,
                @email,
                @nome,
                @senha,
                @cargo,
                true
            );
            """;

        await using var connection = await database.OpenConnectionAsync(cancellationToken);

        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        await using (var command = new NpgsqlCommand(sql, connection, transaction))
        {
            command.Parameters.AddWithValue("id", usuario.Id);
            command.Parameters.AddWithValue("email", usuario.Email);
            command.Parameters.AddWithValue("nome", usuario.Nome);
            command.Parameters.AddWithValue("senha", usuario.SenhaHash);
            command.Parameters.AddWithValue("cargo", usuario.Cargo.ToString());

            await command.ExecuteNonQueryAsync(cancellationToken);
        }
        await SubstituirTurmas(connection, transaction, usuario.Id, turmaIds, cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return usuario.Id;
    }

    public async Task<bool> Atualizar(Guid id, string nome, CargoUsuario cargo, bool ativo, IReadOnlyList<Guid> turmaIds, CancellationToken cancellationToken = default)
    {
        const string sql = """
            UPDATE
                usuarios
            SET
                nome = @nome,
                cargo = @cargo,
                ativo = @ativo
            WHERE
                id = @id;
            """;

        await using var connection = await database.OpenConnectionAsync(cancellationToken);

        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        await using var command = new NpgsqlCommand(sql, connection, transaction);

        command.Parameters.AddWithValue("id", id);
        command.Parameters.AddWithValue("nome", nome);
        command.Parameters.AddWithValue("cargo", cargo.ToString());
        command.Parameters.AddWithValue("ativo", ativo);
        var changed = await command.ExecuteNonQueryAsync(cancellationToken) > 0;

        if (changed) await SubstituirTurmas(connection, transaction, id, turmaIds, cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return changed;
    }

    public async Task<bool> AtualizarPerfil(Guid id, string nome, string? sexo, DateOnly? nascimento, CancellationToken cancellationToken = default)
    {
        const string sql = """
            UPDATE
                usuarios
            SET
                nome = @nome,
                sexo = @sexo,
                data_nascimento = @nascimento
            WHERE
                id = @id;
            """;

        await using var connection = await database.OpenConnectionAsync(cancellationToken);

        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("id", id);
        command.Parameters.AddWithValue("nome", nome);
        command.Parameters.AddWithValue("sexo", (object?)sexo ?? DBNull.Value);
        command.Parameters.AddWithValue("nascimento", (object?)nascimento ?? DBNull.Value);

        return await command.ExecuteNonQueryAsync(cancellationToken) > 0;
    }

    public async Task<bool> Excluir(Guid id, CancellationToken cancellationToken = default)
    {
        const string sql = """
            DELETE FROM
                usuarios
            WHERE
                id = @id;
            """;

        await using var connection = await database.OpenConnectionAsync(cancellationToken);

        await using var command = new NpgsqlCommand(sql, connection);

        command.Parameters.AddWithValue("id", id);

        return await command.ExecuteNonQueryAsync(cancellationToken) > 0;
    }

    private static async Task SubstituirTurmas(NpgsqlConnection connection, NpgsqlTransaction transaction, Guid usuarioId, IReadOnlyList<Guid> ids, CancellationToken cancellationToken)
    {
        await using (var delete = new NpgsqlCommand(UsuarioSql.DeleteUserClasses, connection, transaction))
        {
            delete.Parameters.AddWithValue("id", usuarioId);

            await delete.ExecuteNonQueryAsync(cancellationToken);
        }
        foreach (var turmaId in ids.Distinct())
        {
            await using var insert = new NpgsqlCommand(UsuarioSql.InsertUserClass, connection, transaction);
            insert.Parameters.AddWithValue("usuario", usuarioId);
            insert.Parameters.AddWithValue("turma", turmaId);

            await insert.ExecuteNonQueryAsync(cancellationToken);
        }
    }

    private static Usuario Map(NpgsqlDataReader reader) => new()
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
