using EduControl.Server.Data;
using EduControl.Server.Models;
using Npgsql;

namespace EduControl.Server.Repositories;

public sealed class RecuperacaoRepository(Database database)
{
    public async Task<List<Recuperacao>> Listar(IReadOnlySet<Guid>? turmas, CancellationToken cancellationToken = default)
    {
        const string select = """
            SELECT
                id,
                aluno_id,
                turma_id,
                disciplina,
                periodo,
                nota,
                registrada_em
            FROM
                recuperacoes
            """;

        var sql = select
            + (turmas is null ? "" : "\nWHERE turma_id = ANY(@turmas)")
            + "\nORDER BY registrada_em DESC;";
        var result = new List<Recuperacao>();

        await using var connection = await database.OpenConnectionAsync(cancellationToken);

        await using var command = new NpgsqlCommand(sql, connection);

        if (turmas is not null) command.Parameters.AddWithValue("turmas", turmas.ToArray());

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);

        while (await reader.ReadAsync(cancellationToken))
            result.Add(new Recuperacao
            {
                Id = reader.GetGuid(0),
                AlunoId = reader.GetGuid(1),
                TurmaId = reader.GetGuid(2),
                Disciplina = reader.GetString(3),
                Periodo = reader.GetString(4),
                Nota = reader.GetDecimal(5),
                RegistradaEm = reader.GetFieldValue<DateTimeOffset>(6)
            });

        return result;
    }

    public async Task<Guid> Salvar(Recuperacao recuperacao, Guid usuarioId, CancellationToken cancellationToken = default)
    {
        const string sql = """
            INSERT INTO recuperacoes
            (
                id,
                aluno_id,
                turma_id,
                disciplina,
                periodo,
                nota,
                registrada_por
            )
            VALUES
            (
                @id,
                @aluno,
                @turma,
                @disciplina,
                @periodo,
                @nota,
                @usuario
            )
            ON CONFLICT
                (aluno_id, turma_id, disciplina, periodo)
            DO UPDATE SET
                nota = excluded.nota,
                registrada_por = excluded.registrada_por,
                registrada_em = now()
            RETURNING
                id;
            """;

        await using var connection = await database.OpenConnectionAsync(cancellationToken);

        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("id", recuperacao.Id);
        command.Parameters.AddWithValue("aluno", recuperacao.AlunoId);
        command.Parameters.AddWithValue("turma", recuperacao.TurmaId);
        command.Parameters.AddWithValue("disciplina", recuperacao.Disciplina);
        command.Parameters.AddWithValue("periodo", recuperacao.Periodo);
        command.Parameters.AddWithValue("nota", recuperacao.Nota);
        command.Parameters.AddWithValue("usuario", usuarioId);

        return (Guid)(await command.ExecuteScalarAsync(cancellationToken))!;
    }
}
