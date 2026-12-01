using Npgsql;

namespace EduControl.Server.Repositories;

public sealed class Database(NpgsqlDataSource dataSource)
{
    public ValueTask<NpgsqlConnection> OpenConnectionAsync(CancellationToken cancellationToken = default) =>
        dataSource.OpenConnectionAsync(cancellationToken);

    public async Task MigrateAsync(CancellationToken cancellationToken = default)
    {
        const string sql = """
            BEGIN;

            ALTER TABLE lancamentos
                ADD COLUMN IF NOT EXISTS tipo varchar(20) NOT NULL DEFAULT 'Avaliacao',
                ADD COLUMN IF NOT EXISTS data_aula date,
                ADD COLUMN IF NOT EXISTS justificativa_reabertura varchar(500),
                ADD COLUMN IF NOT EXISTS reaberto_por uuid,
                ADD COLUMN IF NOT EXISTS reaberto_em timestamptz;

            ALTER TABLE lancamentos
                ALTER COLUMN atividade_id DROP NOT NULL,
                ALTER COLUMN nota DROP NOT NULL;

            ALTER TABLE lancamentos
                DROP CONSTRAINT IF EXISTS lancamentos_aluno_id_atividade_id_periodo_key;

            CREATE UNIQUE INDEX IF NOT EXISTS ux_lancamentos_avaliacao
                ON lancamentos (aluno_id, atividade_id, periodo)
                WHERE tipo = 'Avaliacao';

            CREATE UNIQUE INDEX IF NOT EXISTS ux_lancamentos_frequencia
                ON lancamentos (aluno_id, turma_id, disciplina, data_aula)
                WHERE tipo = 'Frequencia';

            INSERT INTO schema_migrations
            (
                version,
                description
            )
            VALUES
            (
                2,
                'Separação entre notas e frequência'
            )
            ON CONFLICT (version) DO NOTHING;

            COMMIT;
            """;

        await using var connection = await OpenConnectionAsync(cancellationToken);
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}
