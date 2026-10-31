using EduControl.Server.Data;
using EduControl.Server.Models;
using Npgsql;

namespace EduControl.Server.Repositories;

public sealed class AlunoRepository(Database database)
{
    private const string SelectSql = """
        SELECT
            a.id,
            a.nome,
            a.email,
            a.turma_id,
            t.nome,
            a.data_nascimento,
            a.sexo,
            a.cor
        FROM
            alunos AS a
        INNER JOIN
            turmas AS t ON t.id = a.turma_id
        """;

    public async Task<List<Aluno>> Listar(IReadOnlySet<Guid>? turmas, CancellationToken cancellationToken = default)
    {
        var sql = SelectSql
            + (turmas is null ? "" : "\nWHERE a.turma_id = ANY(@turmas)")
            + "\nORDER BY a.nome;";
        var result = new List<Aluno>();

        await using var connection = await database.OpenConnectionAsync(cancellationToken);

        await using var command = new NpgsqlCommand(sql, connection);

        if (turmas is not null) command.Parameters.AddWithValue("turmas", turmas.ToArray());

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);

        while (await reader.ReadAsync(cancellationToken)) result.Add(Map(reader));

        return result;
    }

    public async Task<Aluno?> Obter(Guid id, CancellationToken cancellationToken = default)
    {
        await using var connection = await database.OpenConnectionAsync(cancellationToken);

        await using var command = new NpgsqlCommand(
            SelectSql + "\nWHERE a.id = @id;",
            connection);

        command.Parameters.AddWithValue("id", id);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);

        return await reader.ReadAsync(cancellationToken) ? Map(reader) : null;
    }

    public async Task<Guid> Criar(Aluno aluno, CancellationToken cancellationToken = default)
    {
        const string sql = """
            INSERT INTO alunos
            (
                id,
                nome,
                email,
                turma_id,
                data_nascimento,
                sexo,
                cor
            )
            VALUES
            (
                @id,
                @nome,
                @email,
                @turma,
                @nascimento,
                @sexo,
                @cor
            );
            """;

        await using var connection = await database.OpenConnectionAsync(cancellationToken);

        await using var command = new NpgsqlCommand(sql, connection);
        Bind(command, aluno);

        await command.ExecuteNonQueryAsync(cancellationToken);

        return aluno.Id;
    }

    public async Task<bool> Atualizar(Aluno aluno, CancellationToken cancellationToken = default)
    {
        const string sql = """
            UPDATE
                alunos
            SET
                nome = @nome,
                email = @email,
                turma_id = @turma,
                data_nascimento = @nascimento,
                sexo = @sexo,
                cor = @cor
            WHERE
                id = @id;
            """;

        await using var connection = await database.OpenConnectionAsync(cancellationToken);

        await using var command = new NpgsqlCommand(sql, connection);
        Bind(command, aluno);

        return await command.ExecuteNonQueryAsync(cancellationToken) > 0;
    }

    public async Task<bool> Excluir(Guid id, CancellationToken cancellationToken = default)
    {
        const string sql = """
            DELETE FROM
                alunos
            WHERE
                id = @id;
            """;

        await using var connection = await database.OpenConnectionAsync(cancellationToken);

        await using var command = new NpgsqlCommand(sql, connection);

        command.Parameters.AddWithValue("id", id);

        return await command.ExecuteNonQueryAsync(cancellationToken) > 0;
    }

    public async Task<bool> EmailExiste(string email, Guid? ignorarId, CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT EXISTS
            (
                SELECT
                    1
                FROM
                    alunos
                WHERE
                    lower(email) = lower(@email)
                    AND (@id IS NULL OR id <> @id)
            );
            """;

        await using var connection = await database.OpenConnectionAsync(cancellationToken);

        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("email", email);
        command.Parameters.AddWithValue("id", (object?)ignorarId ?? DBNull.Value);

        return (bool)(await command.ExecuteScalarAsync(cancellationToken) ?? false);
    }

    private static void Bind(NpgsqlCommand command, Aluno aluno)
    {
        command.Parameters.AddWithValue("id", aluno.Id);
        command.Parameters.AddWithValue("nome", aluno.Nome);
        command.Parameters.AddWithValue("email", aluno.Email);
        command.Parameters.AddWithValue("turma", aluno.TurmaId);
        command.Parameters.AddWithValue("nascimento", (object?)aluno.DataNascimento ?? DBNull.Value);
        command.Parameters.AddWithValue("sexo", (object?)aluno.Sexo ?? DBNull.Value);
        command.Parameters.AddWithValue("cor", aluno.Cor);
    }

    private static Aluno Map(NpgsqlDataReader reader) => new()
    {
        Id = reader.GetGuid(0),
        Nome = reader.GetString(1),
        Email = reader.GetString(2),
        TurmaId = reader.GetGuid(3),
        Turma = reader.GetString(4),
        DataNascimento = reader.IsDBNull(5) ? null : reader.GetFieldValue<DateOnly>(5),
        Sexo = reader.IsDBNull(6) ? null : reader.GetString(6),
        Cor = reader.GetString(7)
    };
}
