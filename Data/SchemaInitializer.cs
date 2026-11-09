using Npgsql;

namespace EduControl.Server.Data;

public sealed class SchemaInitializer(NpgsqlDataSource dataSource)
{
    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        await using (var history = new NpgsqlCommand(MigrationHistorySql, connection, transaction))
        {
            await history.ExecuteNonQueryAsync(cancellationToken);
        }

        await using (var applied = new NpgsqlCommand(
            "SELECT EXISTS (SELECT 1 FROM schema_migrations WHERE version = @version);",
            connection,
            transaction))
        {
            applied.Parameters.AddWithValue("version", SchemaVersion);

            if ((bool)(await applied.ExecuteScalarAsync(cancellationToken) ?? false))
            {
                await transaction.CommitAsync(cancellationToken);

                return;
            }
        }

        await using (var command = new NpgsqlCommand(SchemaSql, connection, transaction))
        {
            await command.ExecuteNonQueryAsync(cancellationToken);
        }

        await using (var record = new NpgsqlCommand(
            "INSERT INTO schema_migrations (version, description) VALUES (@version, @description);",
            connection,
            transaction))
        {
            record.Parameters.AddWithValue("version", SchemaVersion);
            record.Parameters.AddWithValue("description", "Esquema inicial do EduControl");
            await record.ExecuteNonQueryAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
    }

    private const int SchemaVersion = 1;

    private const string MigrationHistorySql = """
        CREATE TABLE IF NOT EXISTS schema_migrations
        (
            version integer PRIMARY KEY,
            description varchar(200) NOT NULL,
            applied_at timestamptz NOT NULL DEFAULT now()
        );
        """;

    private const string SchemaSql = """
        CREATE TABLE IF NOT EXISTS usuarios (
            id uuid PRIMARY KEY,
            email varchar(254) NOT NULL,
            nome varchar(100) NOT NULL,
            senha_hash text NOT NULL,
            cargo varchar(30) NOT NULL,
            sexo varchar(30),
            data_nascimento date,
            ativo boolean NOT NULL DEFAULT true,
            criado_em timestamptz NOT NULL DEFAULT now(),
            CONSTRAINT ck_usuarios_cargo CHECK (cargo IN ('Diretor', 'Professor'))
        );
        CREATE UNIQUE INDEX IF NOT EXISTS
            ux_usuarios_email
        ON
            usuarios (lower(email));

        CREATE TABLE IF NOT EXISTS turmas (
            id uuid PRIMARY KEY,
            nome varchar(50) NOT NULL UNIQUE,
            ano integer NOT NULL,
            identificador varchar(10) NOT NULL,
            ativa boolean NOT NULL DEFAULT true,
            CONSTRAINT ck_turmas_ano CHECK (ano BETWEEN 1 AND 12)
        );

        CREATE TABLE IF NOT EXISTS usuario_turmas (
            usuario_id uuid NOT NULL REFERENCES usuarios(id) ON DELETE CASCADE,
            turma_id uuid NOT NULL REFERENCES turmas(id) ON DELETE RESTRICT,
            PRIMARY KEY (usuario_id, turma_id)
        );

        CREATE TABLE IF NOT EXISTS alunos (
            id uuid PRIMARY KEY,
            nome varchar(100) NOT NULL,
            email varchar(254) NOT NULL,
            turma_id uuid NOT NULL REFERENCES turmas(id) ON DELETE RESTRICT,
            data_nascimento date,
            sexo varchar(30),
            cor varchar(30) NOT NULL DEFAULT 'blue',
            criado_em timestamptz NOT NULL DEFAULT now()
        );
        CREATE UNIQUE INDEX IF NOT EXISTS
            ux_alunos_email
        ON
            alunos (lower(email));

        CREATE INDEX IF NOT EXISTS
            ix_alunos_turma
        ON
            alunos (turma_id);

        CREATE TABLE IF NOT EXISTS atividades (
            id uuid PRIMARY KEY,
            titulo varchar(120) NOT NULL,
            disciplina varchar(80) NOT NULL,
            turma_id uuid NOT NULL REFERENCES turmas(id) ON DELETE RESTRICT,
            periodo varchar(50) NOT NULL,
            avaliacao_obrigatoria boolean NOT NULL DEFAULT false,
            prazo timestamp NOT NULL,
            status varchar(20) NOT NULL DEFAULT 'Pendente',
            icone varchar(12) NOT NULL DEFAULT '✳',
            tom varchar(30) NOT NULL DEFAULT 'lavender',
            criada_por uuid NOT NULL REFERENCES usuarios(id) ON DELETE RESTRICT,
            criada_em timestamptz NOT NULL DEFAULT now(),
            atualizada_em timestamptz NOT NULL DEFAULT now(),
            CONSTRAINT ck_atividades_status
                CHECK (status IN ('Pendente', 'Aprovada', 'Recusada'))
        );
        CREATE INDEX IF NOT EXISTS
            ix_atividades_turma
        ON
            atividades (turma_id);

        CREATE TABLE IF NOT EXISTS lancamentos (
            id uuid PRIMARY KEY,
            aluno_id uuid NOT NULL REFERENCES alunos(id) ON DELETE RESTRICT,
            atividade_id uuid NOT NULL REFERENCES atividades(id) ON DELETE RESTRICT,
            turma_id uuid NOT NULL REFERENCES turmas(id) ON DELETE RESTRICT,
            disciplina varchar(80) NOT NULL,
            periodo varchar(50) NOT NULL,
            nota numeric(5,2) NOT NULL,
            faltas integer NOT NULL DEFAULT 0,
            status varchar(20) NOT NULL DEFAULT 'Rascunho',
            enviado_em timestamptz,
            justificativa varchar(500),
            justificativa_reabertura varchar(500),
            reaberto_por uuid REFERENCES usuarios(id) ON DELETE SET NULL,
            reaberto_em timestamptz,
            revisado_por uuid REFERENCES usuarios(id) ON DELETE SET NULL,
            revisado_em timestamptz,
            criado_por uuid NOT NULL REFERENCES usuarios(id) ON DELETE RESTRICT,
            criado_em timestamptz NOT NULL DEFAULT now(),
            atualizado_em timestamptz NOT NULL DEFAULT now(),
            CONSTRAINT ck_lancamentos_nota CHECK (nota BETWEEN 0 AND 10),
            CONSTRAINT ck_lancamentos_faltas CHECK (faltas >= 0),
            CONSTRAINT ck_lancamentos_status
                CHECK (status IN ('Rascunho', 'Pendente', 'Aprovado', 'Devolvido')),
            UNIQUE (aluno_id, atividade_id, periodo)
        );
        CREATE INDEX IF NOT EXISTS
            ix_lancamentos_turma
        ON
            lancamentos (turma_id);

        CREATE TABLE IF NOT EXISTS recuperacoes (
            id uuid PRIMARY KEY,
            aluno_id uuid NOT NULL REFERENCES alunos(id) ON DELETE RESTRICT,
            turma_id uuid NOT NULL REFERENCES turmas(id) ON DELETE RESTRICT,
            disciplina varchar(80) NOT NULL,
            periodo varchar(50) NOT NULL,
            nota numeric(5,2) NOT NULL,
            registrada_por uuid NOT NULL REFERENCES usuarios(id) ON DELETE RESTRICT,
            registrada_em timestamptz NOT NULL DEFAULT now(),
            CONSTRAINT ck_recuperacoes_nota CHECK (nota BETWEEN 0 AND 10),
            UNIQUE (aluno_id, turma_id, disciplina, periodo)
        );

        CREATE TABLE IF NOT EXISTS notificacoes (
            id uuid PRIMARY KEY,
            usuario_id uuid NOT NULL REFERENCES usuarios(id) ON DELETE CASCADE,
            chave_evento varchar(180) NOT NULL,
            titulo varchar(120) NOT NULL,
            mensagem varchar(500) NOT NULL,
            criada_em timestamptz NOT NULL DEFAULT now(),
            lida boolean NOT NULL DEFAULT false,
            UNIQUE (usuario_id, chave_evento)
        );
        CREATE INDEX IF NOT EXISTS
            ix_notificacoes_usuario
        ON
            notificacoes (usuario_id, criada_em DESC);

        CREATE TABLE IF NOT EXISTS auditoria (
            id uuid PRIMARY KEY,
            usuario_id uuid REFERENCES usuarios(id) ON DELETE SET NULL,
            entidade varchar(80) NOT NULL,
            entidade_id uuid,
            acao varchar(80) NOT NULL,
            detalhes jsonb,
            criada_em timestamptz NOT NULL DEFAULT now()
        );
        """;
}
