using EduControl.Server.Data;
using EduControl.Server.Models;
using Npgsql;

namespace EduControl.Server.Repositories;

public sealed class NotificacaoRepository(
    Database database,
    ILogger<NotificacaoRepository> logger)
{
    public async Task<List<Notificacao>> Listar(Guid usuarioId, CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT
                id,
                chave_evento,
                titulo,
                mensagem,
                criada_em,
                lida
            FROM
                notificacoes
            WHERE
                usuario_id = @usuario
            ORDER BY
                criada_em DESC
            LIMIT 200;
            """;
        var result = new List<Notificacao>();

        await using var connection = await database.OpenConnectionAsync(cancellationToken);

        await using var command = new NpgsqlCommand(sql, connection);

        command.Parameters.AddWithValue("usuario", usuarioId);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);

        while (await reader.ReadAsync(cancellationToken))
            result.Add(new Notificacao
            {
                Id = reader.GetGuid(0),
                ChaveEvento = reader.GetString(1),
                Titulo = reader.GetString(2),
                Mensagem = reader.GetString(3),
                CriadaEm = reader.GetFieldValue<DateTimeOffset>(4),
                Lida = reader.GetBoolean(5)
            });

        return result;
    }

    public async Task CriarParaCargo(CargoUsuario cargo, string chave, string titulo, string mensagem, CancellationToken cancellationToken = default)
    {
        const string sql = """
            INSERT INTO notificacoes
            (
                id,
                usuario_id,
                chave_evento,
                titulo,
                mensagem
            )
            SELECT
                gen_random_uuid(),
                id,
                @chave,
                @titulo,
                @mensagem
            FROM
                usuarios
            WHERE
                cargo = @cargo
                AND ativo = true
            ON CONFLICT
                (usuario_id, chave_evento)
            DO NOTHING;
            """;

        await using var connection = await database.OpenConnectionAsync(cancellationToken);

        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("cargo", cargo.ToString());
        command.Parameters.AddWithValue("chave", chave);
        command.Parameters.AddWithValue("titulo", titulo);
        command.Parameters.AddWithValue("mensagem", mensagem);

        await ExecuteNotification(command, cancellationToken);
    }

    public async Task Criar(Guid usuarioId, string chave, string titulo, string mensagem, CancellationToken cancellationToken = default)
    {
        const string sql = """
            INSERT INTO notificacoes
            (
                id,
                usuario_id,
                chave_evento,
                titulo,
                mensagem
            )
            VALUES
            (
                @id,
                @usuario,
                @chave,
                @titulo,
                @mensagem
            )
            ON CONFLICT
                (usuario_id, chave_evento)
            DO NOTHING;
            """;

        await using var connection = await database.OpenConnectionAsync(cancellationToken);

        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("id", Guid.NewGuid());
        command.Parameters.AddWithValue("usuario", usuarioId);
        command.Parameters.AddWithValue("chave", chave);
        command.Parameters.AddWithValue("titulo", titulo);
        command.Parameters.AddWithValue("mensagem", mensagem);

        await ExecuteNotification(command, cancellationToken);
    }

    public async Task CriarParaResponsavelDoLancamento(
        Guid lancamentoId,
        string chave,
        string titulo,
        string mensagem,
        CancellationToken cancellationToken = default)
    {
        const string sql = """
            INSERT INTO notificacoes
            (
                id,
                usuario_id,
                chave_evento,
                titulo,
                mensagem
            )
            SELECT
                gen_random_uuid(),
                criado_por,
                @chave,
                @titulo,
                @mensagem
            FROM
                lancamentos
            WHERE
                id = @lancamento
            ON CONFLICT
                (usuario_id, chave_evento)
            DO NOTHING;
            """;

        await using var connection = await database.OpenConnectionAsync(cancellationToken);
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("lancamento", lancamentoId);
        command.Parameters.AddWithValue("chave", chave);
        command.Parameters.AddWithValue("titulo", titulo);
        command.Parameters.AddWithValue("mensagem", mensagem);
        await ExecuteNotification(command, cancellationToken);
    }

    public Task<bool> MarcarLida(Guid usuarioId, Guid id, CancellationToken cancellationToken = default) =>
        Execute(
            """
            UPDATE
                notificacoes
            SET
                lida = true
            WHERE
                id = @id
                AND usuario_id = @usuario;
            """,
            usuarioId,
            id,
            cancellationToken);

    public Task<bool> MarcarTodasLidas(Guid usuarioId, CancellationToken cancellationToken = default) =>
        Execute(
            """
            UPDATE
                notificacoes
            SET
                lida = true
            WHERE
                usuario_id = @usuario
                AND lida = false;
            """,
            usuarioId,
            null,
            cancellationToken);

    public Task<bool> Limpar(Guid usuarioId, CancellationToken cancellationToken = default) =>
        Execute(
            """
            DELETE FROM
                notificacoes
            WHERE
                usuario_id = @usuario;
            """,
            usuarioId,
            null,
            cancellationToken);

    private async Task<bool> Execute(string sql, Guid usuarioId, Guid? id, CancellationToken cancellationToken)
    {
        await using var connection = await database.OpenConnectionAsync(cancellationToken);

        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("usuario", usuarioId);

        if (id.HasValue) command.Parameters.AddWithValue("id", id.Value);

        return await command.ExecuteNonQueryAsync(cancellationToken) > 0;
    }

    private async Task ExecuteNotification(NpgsqlCommand command, CancellationToken cancellationToken)
    {
        try
        {
            await command.ExecuteNonQueryAsync(cancellationToken);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Não foi possível criar uma notificação.");
        }
    }
}
