using EduControl.Server.Models;
using Npgsql;
using NpgsqlTypes;

namespace EduControl.Server.Repositories;

public sealed class LancamentoRepository(Database database)
{
    private const string SelectSql = """
        SELECT
            l.id,
            l.aluno_id,
            al.nome,
            l.atividade_id,
            COALESCE(at.titulo, 'Registro de frequência'),
            l.turma_id,
            t.nome,
            l.disciplina,
            l.periodo,
            l.nota,
            l.faltas,
            l.tipo,
            l.data_aula,
            l.status,
            l.enviado_em,
            l.justificativa,
            l.justificativa_reabertura,
            rev.nome,
            l.revisado_em,
            l.criado_por
        FROM
            lancamentos AS l
        INNER JOIN
            alunos AS al ON al.id = l.aluno_id
        LEFT JOIN
            atividades AS at ON at.id = l.atividade_id
        INNER JOIN
            turmas AS t ON t.id = l.turma_id
        LEFT JOIN
            usuarios AS rev ON rev.id = l.revisado_por
        """;

    public async Task<List<Lancamento>> Listar(IReadOnlySet<Guid>? turmas, CancellationToken cancellationToken = default)
    {
        var sql = SelectSql
            + (turmas is null ? "" : "\nWHERE l.turma_id = ANY(@turmas)")
            + "\nORDER BY l.criado_em DESC;";
        var result = new List<Lancamento>();

        await using var connection = await database.OpenConnectionAsync(cancellationToken);

        await using var command = new NpgsqlCommand(sql, connection);

        if (turmas is not null) command.Parameters.AddWithValue("turmas", turmas.ToArray());

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);

        while (await reader.ReadAsync(cancellationToken)) result.Add(LancamentoMapper.Map(reader));

        return result;
    }

    public async Task<Lancamento?> Obter(Guid id, CancellationToken cancellationToken = default)
    {
        await using var connection = await database.OpenConnectionAsync(cancellationToken);

        await using var command = new NpgsqlCommand(
            SelectSql + "\nWHERE l.id = @id;",
            connection);

        command.Parameters.AddWithValue("id", id);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);

        return await reader.ReadAsync(cancellationToken) ? LancamentoMapper.Map(reader) : null;
    }

    public async Task<Guid> Criar(Lancamento lancamento, Guid usuarioId, CancellationToken cancellationToken = default)
    {
        const string sql = """
            INSERT INTO lancamentos
            (
                id,
                aluno_id,
                atividade_id,
                turma_id,
                disciplina,
                periodo,
                nota,
                faltas,
                tipo,
                data_aula,
                status,
                enviado_em,
                criado_por
            )
            VALUES
            (
                @id,
                @aluno,
                @atividade,
                @turma,
                @disciplina,
                @periodo,
                @nota,
                @faltas,
                @tipo,
                @data_aula,
                @status,
                CASE
                    WHEN @status = 'Pendente' THEN now()
                    ELSE NULL
                END,
                @usuario
            );
            """;

        await using var connection = await database.OpenConnectionAsync(cancellationToken);

        await using var command = new NpgsqlCommand(sql, connection);
        Bind(command, lancamento);
        command.Parameters.AddWithValue("usuario", usuarioId);

        await command.ExecuteNonQueryAsync(cancellationToken);

        return lancamento.Id;
    }

    public async Task<bool> Atualizar(Lancamento lancamento, Guid usuarioId, CancellationToken cancellationToken = default)
    {
        const string sql = """
            UPDATE
                lancamentos
            SET
                aluno_id = @aluno,
                atividade_id = @atividade,
                turma_id = @turma,
                disciplina = @disciplina,
                periodo = @periodo,
                nota = @nota,
                faltas = @faltas,
                tipo = @tipo,
                data_aula = @data_aula,
                status = @status,
                enviado_em = CASE
                    WHEN @status = 'Pendente' THEN now()
                    ELSE enviado_em
                END,
                justificativa = NULL,
                atualizado_em = now()
            WHERE
                id = @id
                AND criado_por = @usuario
                AND status IN ('Rascunho', 'Devolvido');
            """;

        await using var connection = await database.OpenConnectionAsync(cancellationToken);

        await using var command = new NpgsqlCommand(sql, connection);
        Bind(command, lancamento);
        command.Parameters.AddWithValue("usuario", usuarioId);

        return await command.ExecuteNonQueryAsync(cancellationToken) > 0;
    }

    public async Task<bool> Enviar(Guid id, Guid usuarioId, CancellationToken cancellationToken = default)
    {
        const string sql = """
            UPDATE
                lancamentos
            SET
                status = 'Pendente',
                enviado_em = now(),
                justificativa = NULL,
                atualizado_em = now()
            WHERE
                id = @id
                AND criado_por = @usuario
                AND status IN ('Rascunho', 'Devolvido');
            """;

        return await ExecuteTransition(id, sql, usuarioId, null, cancellationToken);
    }

    public Task<bool> Aprovar(Guid id, Guid revisorId, CancellationToken cancellationToken = default) =>
        ExecuteTransition(
            id,
            """
            UPDATE
                lancamentos
            SET
                status = 'Aprovado',
                justificativa = NULL,
                revisado_por = @usuario,
                revisado_em = now(),
                atualizado_em = now()
            WHERE
                id = @id
                AND status = 'Pendente';
            """,
            revisorId,
            null,
            cancellationToken);

    public Task<bool> Devolver(Guid id, Guid revisorId, string justificativa, CancellationToken cancellationToken = default) =>
        ExecuteTransition(
            id,
            """
            UPDATE
                lancamentos
            SET
                status = 'Devolvido',
                justificativa = @justificativa,
                revisado_por = @usuario,
                revisado_em = now(),
                atualizado_em = now()
            WHERE
                id = @id
                AND status = 'Pendente';
            """,
            revisorId,
            justificativa,
            cancellationToken);

    public Task<bool> Reabrir(Guid id, Guid revisorId, string justificativa, CancellationToken cancellationToken = default) =>
        ExecuteTransition(
            id,
            """
            UPDATE
                lancamentos
            SET
                status = 'Rascunho',
                justificativa = NULL,
                justificativa_reabertura = @justificativa,
                reaberto_por = @usuario,
                reaberto_em = now(),
                atualizado_em = now()
            WHERE
                id = @id
                AND status = 'Aprovado';
            """,
            revisorId,
            justificativa,
            cancellationToken);

    public async Task<bool> Excluir(Guid id, Guid usuarioId, CancellationToken cancellationToken = default)
    {
        const string sql = """
            DELETE FROM
                lancamentos
            WHERE
                id = @id
                AND criado_por = @usuario
                AND status = 'Rascunho';
            """;

        await using var connection = await database.OpenConnectionAsync(cancellationToken);

        await using var command = new NpgsqlCommand(sql, connection);

        command.Parameters.AddWithValue("id", id);
        command.Parameters.AddWithValue("usuario", usuarioId);

        return await command.ExecuteNonQueryAsync(cancellationToken) > 0;
    }

    private async Task<bool> ExecuteTransition(Guid id, string sql, Guid? userId, string? reason, CancellationToken cancellationToken)
    {
        await using var connection = await database.OpenConnectionAsync(cancellationToken);

        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("id", id);

        if (userId.HasValue) command.Parameters.AddWithValue("usuario", userId.Value);

        if (reason is not null) command.Parameters.AddWithValue("justificativa", reason);

        return await command.ExecuteNonQueryAsync(cancellationToken) > 0;
    }

    private static void Bind(NpgsqlCommand command, Lancamento item)
    {
        command.Parameters.AddWithValue("id", item.Id);
        command.Parameters.AddWithValue("aluno", item.AlunoId);
        command.Parameters.Add("atividade", NpgsqlDbType.Uuid).Value = (object?)item.AtividadeId ?? DBNull.Value;
        command.Parameters.AddWithValue("turma", item.TurmaId);
        command.Parameters.AddWithValue("disciplina", item.Disciplina);
        command.Parameters.AddWithValue("periodo", item.Periodo);
        command.Parameters.Add("nota", NpgsqlDbType.Numeric).Value = (object?)item.Nota ?? DBNull.Value;
        command.Parameters.AddWithValue("faltas", item.Faltas);
        command.Parameters.AddWithValue("tipo", item.Tipo.ToString());
        command.Parameters.Add("data_aula", NpgsqlDbType.Date).Value = (object?)item.DataAula ?? DBNull.Value;
        command.Parameters.AddWithValue("status", item.Status.ToString());
    }

}
