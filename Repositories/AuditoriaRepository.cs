using System.Text.Json;
using EduControl.Server.Data;
using Npgsql;
using NpgsqlTypes;

namespace EduControl.Server.Repositories;

public sealed class AuditoriaRepository(
    Database database,
    ILogger<AuditoriaRepository> logger)
{
    public async Task Registrar(Guid? usuarioId, string entidade, Guid? entidadeId, string acao, object? detalhes = null, CancellationToken cancellationToken = default)
    {
        const string sql = """
            INSERT INTO auditoria
            (
                id,
                usuario_id,
                entidade,
                entidade_id,
                acao,
                detalhes
            )
            VALUES
            (
                @id,
                @usuario,
                @entidade,
                @entidadeId,
                @acao,
                @detalhes
            );
            """;

        await using var connection = await database.OpenConnectionAsync(cancellationToken);

        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("id", Guid.NewGuid());
        command.Parameters.AddWithValue("usuario", (object?)usuarioId ?? DBNull.Value);
        command.Parameters.AddWithValue("entidade", entidade);
        command.Parameters.AddWithValue("entidadeId", (object?)entidadeId ?? DBNull.Value);
        command.Parameters.AddWithValue("acao", acao);
        command.Parameters.AddWithValue("detalhes", NpgsqlDbType.Jsonb, detalhes is null ? DBNull.Value : JsonSerializer.Serialize(detalhes));

        try
        {
            await command.ExecuteNonQueryAsync(cancellationToken);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Não foi possível registrar a auditoria de {Entidade} {EntidadeId}", entidade, entidadeId);
        }
    }
}
