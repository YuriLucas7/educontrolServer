using EduControl.Server.Data;
using EduControl.Server.Models;
using Npgsql;

namespace EduControl.Server.Repositories;

public sealed class TurmaRepository(Database database)
{
    public async Task<List<Turma>> Listar(IReadOnlySet<Guid>? ids, CancellationToken cancellationToken = default)
    {
        const string select = """
            SELECT
                id,
                nome,
                ano,
                identificador,
                ativa
            FROM
                turmas
            """;
        var sql = select
            + (ids is null ? "" : "\nWHERE id = ANY(@ids)")
            + "\nORDER BY ano, nome;";

        var result = new List<Turma>();

        await using var connection = await database.OpenConnectionAsync(cancellationToken);

        await using var command = new NpgsqlCommand(sql, connection);

        if (ids is not null) command.Parameters.AddWithValue("ids", ids.ToArray());

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);

        while (await reader.ReadAsync(cancellationToken)) result.Add(Map(reader));

        return result;
    }

    public async Task<Turma?> Obter(Guid id, CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT
                id,
                nome,
                ano,
                identificador,
                ativa
            FROM
                turmas
            WHERE
                id = @id;
            """;

        await using var connection = await database.OpenConnectionAsync(cancellationToken);

        await using var command = new NpgsqlCommand(sql, connection);

        command.Parameters.AddWithValue("id", id);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);

        return await reader.ReadAsync(cancellationToken) ? Map(reader) : null;
    }

    public async Task<Guid> Criar(Turma turma, CancellationToken cancellationToken = default)
    {
        const string sql = """
            INSERT INTO turmas
            (
                id,
                nome,
                ano,
                identificador,
                ativa
            )
            VALUES
            (
                @id,
                @nome,
                @ano,
                @identificador,
                @ativa
            );
            """;

        await using var connection = await database.OpenConnectionAsync(cancellationToken);

        await using var command = new NpgsqlCommand(sql, connection);
        Bind(command, turma);

        await command.ExecuteNonQueryAsync(cancellationToken);

        return turma.Id;
    }

    public async Task<bool> Atualizar(Turma turma, CancellationToken cancellationToken = default)
    {
        const string sql = """
            UPDATE
                turmas
            SET
                nome = @nome,
                ano = @ano,
                identificador = @identificador,
                ativa = @ativa
            WHERE
                id = @id;
            """;

        await using var connection = await database.OpenConnectionAsync(cancellationToken);

        await using var command = new NpgsqlCommand(sql, connection);
        Bind(command, turma);

        return await command.ExecuteNonQueryAsync(cancellationToken) > 0;
    }

    public async Task<bool> Excluir(Guid id, CancellationToken cancellationToken = default)
    {
        const string sql = """
            DELETE FROM
                turmas
            WHERE
                id = @id;
            """;

        await using var connection = await database.OpenConnectionAsync(cancellationToken);

        await using var command = new NpgsqlCommand(sql, connection);

        command.Parameters.AddWithValue("id", id);

        return await command.ExecuteNonQueryAsync(cancellationToken) > 0;
    }

    private static void Bind(NpgsqlCommand command, Turma turma)
    {
        command.Parameters.AddWithValue("id", turma.Id);
        command.Parameters.AddWithValue("nome", turma.Nome);
        command.Parameters.AddWithValue("ano", turma.Ano);
        command.Parameters.AddWithValue("identificador", turma.Identificador);
        command.Parameters.AddWithValue("ativa", turma.Ativa);
    }

    private static Turma Map(NpgsqlDataReader reader) => new()
    {
        Id = reader.GetGuid(0),
        Nome = reader.GetString(1),
        Ano = reader.GetInt32(2),
        Identificador = reader.GetString(3),
        Ativa = reader.GetBoolean(4)
    };
}
