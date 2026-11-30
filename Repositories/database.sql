CREATE DATABASE educontrol_db WITH ENCODING 'UTF8' TEMPLATE template0;

-- EduControl Server
-- No DBeaver, execute primeiro somente a linha 1 conectado ao banco postgres.
-- Depois, abra uma conexão com educontrol_db e execute a partir do BEGIN.
--
-- Usuários iniciais:
--   diretora@email.com.br  / 12345678
--   professora@email.com.br / 12345678

BEGIN;

CREATE TABLE IF NOT EXISTS schema_migrations
(
    version integer PRIMARY KEY,
    description varchar(200) NOT NULL,
    applied_at timestamptz NOT NULL DEFAULT now()
);

CREATE TABLE IF NOT EXISTS data_protection_keys
(
    friendly_name varchar(200) PRIMARY KEY,
    xml text NOT NULL,
    created_at timestamptz NOT NULL DEFAULT now()
);

CREATE TABLE IF NOT EXISTS usuarios
(
    id uuid PRIMARY KEY,
    email varchar(254) NOT NULL,
    nome varchar(100) NOT NULL,
    senha_hash text NOT NULL,
    cargo varchar(30) NOT NULL,
    sexo varchar(30),
    data_nascimento date,
    ativo boolean NOT NULL DEFAULT true,
    criado_em timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT ck_usuarios_cargo
        CHECK (cargo IN ('Diretor', 'Professor'))
);

CREATE UNIQUE INDEX IF NOT EXISTS ux_usuarios_email
    ON usuarios (lower(email));

CREATE TABLE IF NOT EXISTS turmas
(
    id uuid PRIMARY KEY,
    nome varchar(50) NOT NULL UNIQUE,
    ano integer NOT NULL,
    identificador varchar(10) NOT NULL,
    ativa boolean NOT NULL DEFAULT true,
    CONSTRAINT ck_turmas_ano
        CHECK (ano BETWEEN 1 AND 12)
);

CREATE TABLE IF NOT EXISTS usuario_turmas
(
    usuario_id uuid NOT NULL REFERENCES usuarios (id) ON DELETE CASCADE,
    turma_id uuid NOT NULL REFERENCES turmas (id) ON DELETE RESTRICT,
    PRIMARY KEY (usuario_id, turma_id)
);

CREATE TABLE IF NOT EXISTS alunos
(
    id uuid PRIMARY KEY,
    nome varchar(100) NOT NULL,
    email varchar(254) NOT NULL,
    turma_id uuid NOT NULL REFERENCES turmas (id) ON DELETE RESTRICT,
    data_nascimento date,
    sexo varchar(30),
    cor varchar(30) NOT NULL DEFAULT 'blue',
    criado_em timestamptz NOT NULL DEFAULT now()
);

CREATE UNIQUE INDEX IF NOT EXISTS ux_alunos_email
    ON alunos (lower(email));

CREATE INDEX IF NOT EXISTS ix_alunos_turma
    ON alunos (turma_id);

CREATE TABLE IF NOT EXISTS atividades
(
    id uuid PRIMARY KEY,
    titulo varchar(120) NOT NULL,
    disciplina varchar(80) NOT NULL,
    turma_id uuid NOT NULL REFERENCES turmas (id) ON DELETE RESTRICT,
    periodo varchar(50) NOT NULL,
    avaliacao_obrigatoria boolean NOT NULL DEFAULT false,
    prazo timestamp NOT NULL,
    status varchar(20) NOT NULL DEFAULT 'Pendente',
    icone varchar(12) NOT NULL DEFAULT '✳',
    tom varchar(30) NOT NULL DEFAULT 'lavender',
    criada_por uuid NOT NULL REFERENCES usuarios (id) ON DELETE RESTRICT,
    criada_em timestamptz NOT NULL DEFAULT now(),
    atualizada_em timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT ck_atividades_status
        CHECK (status IN ('Pendente', 'Aprovada', 'Recusada'))
);

CREATE INDEX IF NOT EXISTS ix_atividades_turma
    ON atividades (turma_id);

CREATE TABLE IF NOT EXISTS lancamentos
(
    id uuid PRIMARY KEY,
    aluno_id uuid NOT NULL REFERENCES alunos (id) ON DELETE RESTRICT,
    atividade_id uuid REFERENCES atividades (id) ON DELETE RESTRICT,
    turma_id uuid NOT NULL REFERENCES turmas (id) ON DELETE RESTRICT,
    disciplina varchar(80) NOT NULL,
    periodo varchar(50) NOT NULL,
    nota numeric(5, 2),
    faltas integer NOT NULL DEFAULT 0,
    tipo varchar(20) NOT NULL DEFAULT 'Avaliacao',
    data_aula date,
    status varchar(20) NOT NULL DEFAULT 'Rascunho',
    enviado_em timestamptz,
    justificativa varchar(500),
    justificativa_reabertura varchar(500),
    reaberto_por uuid REFERENCES usuarios (id) ON DELETE SET NULL,
    reaberto_em timestamptz,
    revisado_por uuid REFERENCES usuarios (id) ON DELETE SET NULL,
    revisado_em timestamptz,
    criado_por uuid NOT NULL REFERENCES usuarios (id) ON DELETE RESTRICT,
    criado_em timestamptz NOT NULL DEFAULT now(),
    atualizado_em timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT ck_lancamentos_nota
        CHECK (nota BETWEEN 0 AND 10),
    CONSTRAINT ck_lancamentos_faltas
        CHECK (faltas >= 0),
    CONSTRAINT ck_lancamentos_status
        CHECK (status IN ('Rascunho', 'Pendente', 'Aprovado', 'Devolvido')),
    CONSTRAINT ck_lancamentos_tipo
        CHECK (tipo IN ('Avaliacao', 'Frequencia'))
);

CREATE INDEX IF NOT EXISTS ix_lancamentos_turma
    ON lancamentos (turma_id);

-- Migração para bancos já existentes: separa notas de registros de frequência.
ALTER TABLE lancamentos
    ADD COLUMN IF NOT EXISTS tipo varchar(20) NOT NULL DEFAULT 'Avaliacao',
    ADD COLUMN IF NOT EXISTS data_aula date;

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

CREATE TABLE IF NOT EXISTS recuperacoes
(
    id uuid PRIMARY KEY,
    aluno_id uuid NOT NULL REFERENCES alunos (id) ON DELETE RESTRICT,
    turma_id uuid NOT NULL REFERENCES turmas (id) ON DELETE RESTRICT,
    disciplina varchar(80) NOT NULL,
    periodo varchar(50) NOT NULL,
    nota numeric(5, 2) NOT NULL,
    registrada_por uuid NOT NULL REFERENCES usuarios (id) ON DELETE RESTRICT,
    registrada_em timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT ck_recuperacoes_nota
        CHECK (nota BETWEEN 0 AND 10),
    UNIQUE (aluno_id, turma_id, disciplina, periodo)
);

CREATE TABLE IF NOT EXISTS notificacoes
(
    id uuid PRIMARY KEY,
    usuario_id uuid NOT NULL REFERENCES usuarios (id) ON DELETE CASCADE,
    chave_evento varchar(180) NOT NULL,
    titulo varchar(120) NOT NULL,
    mensagem varchar(500) NOT NULL,
    criada_em timestamptz NOT NULL DEFAULT now(),
    lida boolean NOT NULL DEFAULT false,
    UNIQUE (usuario_id, chave_evento)
);

CREATE INDEX IF NOT EXISTS ix_notificacoes_usuario
    ON notificacoes (usuario_id, criada_em DESC);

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

CREATE TABLE IF NOT EXISTS auditoria
(
    id uuid PRIMARY KEY,
    usuario_id uuid REFERENCES usuarios (id) ON DELETE SET NULL,
    entidade varchar(80) NOT NULL,
    entidade_id uuid,
    acao varchar(80) NOT NULL,
    detalhes jsonb,
    criada_em timestamptz NOT NULL DEFAULT now()
);

INSERT INTO usuarios
(
    id,
    email,
    nome,
    senha_hash,
    cargo
)
VALUES
(
    '10000000-0000-0000-0000-000000000001',
    'diretora@email.com.br',
    'Diretora',
    'AQAAAAIAAYagAAAAEMp1olFs3+DtSwHYwwZn0kGj+DrlHg363TczQpKm8AAT+wYjNebK6+M5Q6cLol5UkQ==',
    'Diretor'
),
(
    '10000000-0000-0000-0000-000000000002',
    'professora@email.com.br',
    'Professora',
    'AQAAAAIAAYagAAAAEAYAyNQQ6JPnTbHOT42GABn/+9WSAN+lZnLUvgwt6HE8sa+1qC9mv6E468sntcZ/5A==',
    'Professor'
)
ON CONFLICT (id) DO NOTHING;

INSERT INTO turmas
(
    id,
    nome,
    ano,
    identificador
)
VALUES
    ('20000000-0000-0000-0000-000000000007', '7º C', 7, 'C'),
    ('20000000-0000-0000-0000-000000000008', '8º A', 8, 'A'),
    ('20000000-0000-0000-0000-000000000009', '8º B', 8, 'B'),
    ('20000000-0000-0000-0000-000000000010', '9º A', 9, 'A')
ON CONFLICT (id) DO NOTHING;

INSERT INTO usuario_turmas
(
    usuario_id,
    turma_id
)
SELECT
    '10000000-0000-0000-0000-000000000002',
    id
FROM
    turmas
ON CONFLICT DO NOTHING;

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
    ('30000000-0000-0000-0000-000000000001', 'Sofia Martins', 'sofia.martins@email.com', '20000000-0000-0000-0000-000000000010', '2011-03-14', 'feminino', 'coral'),
    ('30000000-0000-0000-0000-000000000002', 'Gabriel Costa', 'gabriel.costa@email.com', '20000000-0000-0000-0000-000000000009', '2012-07-22', 'masculino', 'blue'),
    ('30000000-0000-0000-0000-000000000003', 'Beatriz Almeida', 'beatriz.almeida@email.com', '20000000-0000-0000-0000-000000000010', '2011-11-08', 'feminino', 'gold'),
    ('30000000-0000-0000-0000-000000000004', 'Lucas Ferreira', 'lucas.ferreira@email.com', '20000000-0000-0000-0000-000000000007', '2013-01-30', 'masculino', 'green'),
    ('30000000-0000-0000-0000-000000000005', 'Mariana Oliveira', 'mariana.oliveira@email.com', '20000000-0000-0000-0000-000000000008', '2012-05-19', 'feminino', 'lilac')
ON CONFLICT (id) DO NOTHING;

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
    ('40000000-0000-0000-0000-000000000001', 'Revisão de equações', 'Matemática', '20000000-0000-0000-0000-000000000010', '2026 · 2º semestre', true, '2026-10-27 14:30', 'Pendente', '∑', 'lavender', '10000000-0000-0000-0000-000000000002'),
    ('40000000-0000-0000-0000-000000000002', 'Leitura: capítulo 8', 'Português', '20000000-0000-0000-0000-000000000009', '2026 · 2º semestre', true, '2026-10-27 16:00', 'Aprovada', 'Aa', 'mint', '10000000-0000-0000-0000-000000000002'),
    ('40000000-0000-0000-0000-000000000003', 'Experimento de densidade', 'Ciências', '20000000-0000-0000-0000-000000000007', '2026 · 2º semestre', true, '2026-10-28 10:00', 'Pendente', '◉', 'peach', '10000000-0000-0000-0000-000000000002'),
    ('40000000-0000-0000-0000-000000000004', 'Mapa do Brasil', 'Geografia', '20000000-0000-0000-0000-000000000010', '2026 · 2º semestre', false, '2026-10-28 09:00', 'Aprovada', '⌖', 'sky', '10000000-0000-0000-0000-000000000002')
ON CONFLICT (id) DO NOTHING;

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
    status,
    enviado_em,
    justificativa,
    criado_por
)
VALUES
    ('50000000-0000-0000-0000-000000000001', '30000000-0000-0000-0000-000000000001', '40000000-0000-0000-0000-000000000001', '20000000-0000-0000-0000-000000000010', 'Matemática', '2026 · 2º semestre', 8.5, 1, 'Pendente', now(), NULL, '10000000-0000-0000-0000-000000000002'),
    ('50000000-0000-0000-0000-000000000002', '30000000-0000-0000-0000-000000000002', '40000000-0000-0000-0000-000000000002', '20000000-0000-0000-0000-000000000009', 'Português', '2026 · 2º semestre', 7, 2, 'Aprovado', now(), NULL, '10000000-0000-0000-0000-000000000002'),
    ('50000000-0000-0000-0000-000000000003', '30000000-0000-0000-0000-000000000003', '40000000-0000-0000-0000-000000000004', '20000000-0000-0000-0000-000000000010', 'Geografia', '2026 · 2º semestre', 9.2, 0, 'Devolvido', now(), 'Confira o total de faltas antes de reenviar.', '10000000-0000-0000-0000-000000000002'),
    ('50000000-0000-0000-0000-000000000004', '30000000-0000-0000-0000-000000000004', '40000000-0000-0000-0000-000000000003', '20000000-0000-0000-0000-000000000007', 'Ciências', '2026 · 2º semestre', 6.8, 3, 'Rascunho', NULL, NULL, '10000000-0000-0000-0000-000000000002')
ON CONFLICT (id) DO NOTHING;

INSERT INTO schema_migrations
(
    version,
    description
)
VALUES
(
    1,
    'Esquema inicial do EduControl'
)
ON CONFLICT (version) DO NOTHING;

COMMIT;
