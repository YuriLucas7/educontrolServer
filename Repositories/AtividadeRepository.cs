using EduControl.Server.Data;
using EduControl.Server.Models;
using Npgsql;

namespace EduControl.Server.Repositories;

public sealed class AtividadeRepository(Database database)
{
    private const string SelectSql = """
        SELECT
            a.id,
            a.titulo,
            a.disciplina,
            a.turma_id,
            t.nome,
            a.periodo,
            a.avaliacao_obrigatoria,
            a.prazo,
            a.status,
            a.icone,
            a.tom,
            a.criada_por
        FROM
            atividades AS a
        INNER JOIN
            turmas AS t ON t.id = a.turma_id
        """;

    public async Task<List<Atividade>> Listar(IReadOnlySet<Guid>? turmas, CancellationToken cancellationToken = default)
    {
        var sql = SelectSql
            + (turmas is null ? "" : "\nWHERE a.turma_id = ANY(@turmas)")
            + "\nORDER BY a.prazo DESC;";
        var result = new List<Atividade>();

        await using var connection = await database.OpenConnectionAsync(cancellationToken);

        await using var command = new NpgsqlCommand(sql, connection);

        if (turmas is not null) command.Parameters.AddWithValue("turmas", turmas.ToArray());

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);

        while (await reader.ReadAsync(cancellationToken)) result.Add(Map(reader));

        return result;
    }

    public async Task<Atividade?> Obter(Guid id, CancellationToken cancellationToken = default)
    {
        await using var connection = await database.OpenConnectionAsync(cancellationToken);

        await using var command = new NpgsqlCommand(
            SelectSql + "\nWHERE a.id = @id;",
            connection);

        command.Parameters.AddWithValue("id", id);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);

        return await reader.ReadAsync(cancellationToken) ? Map(reader) : null;
    }

    public async Task<Guid> Criar(Atividade atividade, CancellationToken cancellationToken = default)
    {
        const string sql = """
            INSERT INTO atividades
            (
                id,
                titulo,
                disciplina,
                turma_id,
                periodo,
                avaliacao_obrigatoria,
                prazo,
                status,
                icone,
                tom,
                criada_por
            )
            VALUES
            (
                @id,
                @titulo,
                @disciplina,
                @turma,
                @periodo,
                @obrigatoria,
                @prazo,
                @status,
                @icone,
                @tom,
                @usuario
            );
            """;

        await using var connection = await database.OpenConnectionAsync(cancellationToken);

        await using var command = new NpgsqlCommand(sql, connection);
        Bind(command, atividade);

        await command.ExecuteNonQueryAsync(cancellationToken);

        return atividade.Id;
    }

    public async Task<bool> Atualizar(Atividade atividade, Guid usuarioId, CancellationToken cancellationToken = default)
    {
        const string sql = """
            UPDATE
                atividades
            SET
                titulo = @titulo,
                disciplina = @disciplina,
                turma_id = @turma,
                periodo = @periodo,
                avaliacao_obrigatoria = @obrigatoria,
                prazo = @prazo,
                icone = @icone,
                tom = @tom,
                atualizada_em = now()
            WHERE
                id = @id
                AND criada_por = @usuario;
            """;

        await using var connection = await database.OpenConnectionAsync(cancellationToken);

        await using var command = new NpgsqlCommand(sql, connection);
        Bind(command, atividade);
        command.Parameters.AddWithValue("usuario", usuarioId);

        return await command.ExecuteNonQueryAsync(cancellationToken) > 0;
    }

    public async Task<bool> AtualizarStatus(Guid id, StatusAtividade status, CancellationToken cancellationToken = default)
    {
        const string sql = """
            UPDATE
                atividades
            SET
                status = @status,
                atualizada_em = now()
            WHERE
                id = @id
                AND status = 'Pendente';
            """;

        await using var connection = await database.OpenConnectionAsync(cancellationToken);

        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("id", id);
        command.Parameters.AddWithValue("status", status.ToString());

        return await command.ExecuteNonQueryAsync(cancellationToken) > 0;
    }

    public async Task<bool> Excluir(Guid id, Guid usuarioId, CancellationToken cancellationToken = default)
    {
        const string sql = """
            DELETE FROM
                atividades
            WHERE
                id = @id
                AND criada_por = @usuario;
            """;

        await using var connection = await database.OpenConnectionAsync(cancellationToken);

        await using var command = new NpgsqlCommand(sql, connection);

        command.Parameters.AddWithValue("id", id);
        command.Parameters.AddWithValue("usuario", usuarioId);

        return await command.ExecuteNonQueryAsync(cancellationToken) > 0;
    }

    private static void Bind(NpgsqlCommand command, Atividade atividade)
    {
        command.Parameters.AddWithValue("id", atividade.Id);
        command.Parameters.AddWithValue("titulo", atividade.Titulo);
        command.Parameters.AddWithValue("disciplina", atividade.Disciplina);
        command.Parameters.AddWithValue("turma", atividade.TurmaId);
        command.Parameters.AddWithValue("periodo", atividade.Periodo);
        command.Parameters.AddWithValue("obrigatoria", atividade.AvaliacaoObrigatoria);
        command.Parameters.AddWithValue("prazo", atividade.Prazo);
        command.Parameters.AddWithValue("status", atividade.Status.ToString());
        command.Parameters.AddWithValue("icone", atividade.Icone);
        command.Parameters.AddWithValue("tom", atividade.Tom);
        command.Parameters.AddWithValue("usuario", atividade.CriadaPor);
    }

    private static Atividade Map(NpgsqlDataReader reader) => new()
    {
        Id = reader.GetGuid(0),
        Titulo = reader.GetString(1),
        Disciplina = reader.GetString(2),
        TurmaId = reader.GetGuid(3),
        Turma = reader.GetString(4),
        Periodo = reader.GetString(5),
        AvaliacaoObrigatoria = reader.GetBoolean(6),
        Prazo = reader.GetDateTime(7),
        Status = Enum.Parse<StatusAtividade>(reader.GetString(8)),
        Icone = reader.GetString(9),
        Tom = reader.GetString(10),
        CriadaPor = reader.GetGuid(11)
    };
}
