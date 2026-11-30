using EduControl.Server.Models;
using Npgsql;

namespace EduControl.Server.Repositories;

public sealed class SolicitacaoSuporteRepository(Database database)
{
    public async Task<List<SolicitacaoSuporte>> Listar(Guid usuarioId, bool listarTodas, CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT
                s.id,
                s.usuario_id,
                u.nome,
                s.categoria,
                s.motivo,
                s.descricao,
                s.status,
                s.resposta,
                r.nome,
                s.criada_em,
                s.atualizada_em
            FROM
                solicitacoes_suporte AS s
            INNER JOIN
                usuarios AS u ON u.id = s.usuario_id
            LEFT JOIN
                usuarios AS r ON r.id = s.respondida_por
            WHERE
                @listarTodas OR s.usuario_id = @usuarioId
            ORDER BY
                CASE s.status WHEN 'Aberta' THEN 0 WHEN 'Respondida' THEN 1 ELSE 2 END,
                s.criada_em DESC
            LIMIT 200;
            """;
        var result = new List<SolicitacaoSuporte>();
        await using var connection = await database.OpenConnectionAsync(cancellationToken);
        await EnsureTable(connection, cancellationToken);
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("listarTodas", listarTodas);
        command.Parameters.AddWithValue("usuarioId", usuarioId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);

        while (await reader.ReadAsync(cancellationToken)) result.Add(Map(reader));

        return result;
    }

    public async Task<Guid> Criar(SolicitacaoSuporte item, CancellationToken cancellationToken = default)
    {
        const string sql = """
            INSERT INTO solicitacoes_suporte
            (
                id,
                usuario_id,
                categoria,
                motivo,
                descricao
            )
            VALUES
            (
                @id,
                @usuarioId,
                @categoria,
                @motivo,
                @descricao
            );
            """;
        await using var connection = await database.OpenConnectionAsync(cancellationToken);
        await EnsureTable(connection, cancellationToken);
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("id", item.Id);
        command.Parameters.AddWithValue("usuarioId", item.UsuarioId);
        command.Parameters.AddWithValue("categoria", item.Categoria);
        command.Parameters.AddWithValue("motivo", item.Motivo);
        command.Parameters.AddWithValue("descricao", item.Descricao);
        await command.ExecuteNonQueryAsync(cancellationToken);

        return item.Id;
    }

    public async Task<Guid?> Responder(Guid id, Guid respondidaPor, string resposta, CancellationToken cancellationToken = default)
    {
        const string sql = """
            UPDATE
                solicitacoes_suporte
            SET
                status = 'Respondida',
                resposta = @resposta,
                respondida_por = @respondidaPor,
                atualizada_em = now()
            WHERE
                id = @id
                AND status <> 'Fechada'
            RETURNING
                usuario_id;
            """;
        return await UpdateAndReturnUser(id, respondidaPor, resposta, sql, cancellationToken);
    }

    public async Task<Guid?> Encerrar(Guid id, Guid respondidaPor, CancellationToken cancellationToken = default)
    {
        const string sql = """
            UPDATE
                solicitacoes_suporte
            SET
                status = 'Fechada',
                respondida_por = COALESCE(respondida_por, @respondidaPor),
                atualizada_em = now()
            WHERE
                id = @id
                AND status <> 'Fechada'
            RETURNING
                usuario_id;
            """;
        return await UpdateAndReturnUser(id, respondidaPor, null, sql, cancellationToken);
    }

    private async Task<Guid?> UpdateAndReturnUser(Guid id, Guid actorId, string? response, string sql, CancellationToken cancellationToken)
    {
        await using var connection = await database.OpenConnectionAsync(cancellationToken);
        await EnsureTable(connection, cancellationToken);
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("id", id);
        command.Parameters.AddWithValue("respondidaPor", actorId);

        if (response is not null) command.Parameters.AddWithValue("resposta", response);
        var result = await command.ExecuteScalarAsync(cancellationToken);

        return result is Guid userId ? userId : null;
    }

    private static async Task EnsureTable(NpgsqlConnection connection, CancellationToken cancellationToken)
    {
        const string sql = """
            CREATE TABLE IF NOT EXISTS solicitacoes_suporte
            (
                id uuid PRIMARY KEY,
                usuario_id uuid NOT NULL REFERENCES usuarios (id) ON DELETE CASCADE,
                categoria varchar(50) NOT NULL,
                motivo varchar(100) NOT NULL,
                descricao varchar(1000) NOT NULL,
                status varchar(20) NOT NULL DEFAULT 'Aberta',
                resposta varchar(1000),
                respondida_por uuid REFERENCES usuarios (id) ON DELETE SET NULL,
                criada_em timestamptz NOT NULL DEFAULT now(),
                atualizada_em timestamptz NOT NULL DEFAULT now(),
                CONSTRAINT ck_solicitacoes_suporte_status
                    CHECK (status IN ('Aberta', 'Respondida', 'Fechada'))
            );
            CREATE INDEX IF NOT EXISTS ix_solicitacoes_suporte_usuario
                ON solicitacoes_suporte (usuario_id, criada_em DESC);
            """;
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static SolicitacaoSuporte Map(NpgsqlDataReader reader) => new()
    {
        Id = reader.GetGuid(0),
        UsuarioId = reader.GetGuid(1),
        Usuario = reader.GetString(2),
        Categoria = reader.GetString(3),
        Motivo = reader.GetString(4),
        Descricao = reader.GetString(5),
        Status = reader.GetString(6),
        Resposta = reader.IsDBNull(7) ? null : reader.GetString(7),
        RespondidoPor = reader.IsDBNull(8) ? null : reader.GetString(8),
        CriadaEm = reader.GetFieldValue<DateTimeOffset>(9),
        AtualizadaEm = reader.GetFieldValue<DateTimeOffset>(10)
    };
}
