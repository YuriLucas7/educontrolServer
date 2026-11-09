using EduControl.Server.Models;
using Microsoft.AspNetCore.Identity;
using Npgsql;

namespace EduControl.Server.Data;

public sealed class SeedInitializer(
    NpgsqlDataSource dataSource,
    IPasswordHasher<Usuario> passwordHasher)
{
    private static readonly Guid DirectorId = Guid.Parse("10000000-0000-0000-0000-000000000001");
    private static readonly Guid TeacherId = Guid.Parse("10000000-0000-0000-0000-000000000002");

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);

        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        await SeedUsers(connection, transaction, cancellationToken);

        await Execute(connection, transaction, SeedSchoolSql, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    private async Task SeedUsers(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        CancellationToken cancellationToken)
    {
        const string sql = """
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
                @id,
                @email,
                @nome,
                @senha,
                @cargo
            )
            ON CONFLICT
                (id)
            DO NOTHING;
            """;
        foreach (var user in new[]
        {
            new Usuario { Id = DirectorId, Email = "diretora@email.com.br", Nome = "Diretora", Cargo = CargoUsuario.Diretor },
            new Usuario { Id = TeacherId, Email = "professora@email.com.br", Nome = "Professora", Cargo = CargoUsuario.Professor }
        })
        {
            await using var command = new NpgsqlCommand(sql, connection, transaction);

            command.Parameters.AddWithValue("id", user.Id);
            command.Parameters.AddWithValue("email", user.Email);
            command.Parameters.AddWithValue("nome", user.Nome);
            command.Parameters.AddWithValue("senha", passwordHasher.HashPassword(user, "12345678"));
            command.Parameters.AddWithValue("cargo", user.Cargo.ToString());

            await command.ExecuteNonQueryAsync(cancellationToken);
        }
    }

    private static async Task Execute(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        string sql,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(sql, connection, transaction);

        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private const string SeedSchoolSql = """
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
        ON CONFLICT
            (id)
        DO NOTHING;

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
        WHERE
            id IN
            (
                '20000000-0000-0000-0000-000000000007',
                '20000000-0000-0000-0000-000000000008',
                '20000000-0000-0000-0000-000000000009',
                '20000000-0000-0000-0000-000000000010'
            )
        ON CONFLICT
        DO NOTHING;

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
        ON CONFLICT
            (id)
        DO NOTHING;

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
        ON CONFLICT
            (id)
        DO NOTHING;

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
            ('50000000-0000-0000-0000-000000000001', '30000000-0000-0000-0000-000000000001', '40000000-0000-0000-0000-000000000001', '20000000-0000-0000-0000-000000000010', 'Matemática', '2026 · 2º semestre', 8.5, 1, 'Pendente', now(), null, '10000000-0000-0000-0000-000000000002'),
            ('50000000-0000-0000-0000-000000000002', '30000000-0000-0000-0000-000000000002', '40000000-0000-0000-0000-000000000002', '20000000-0000-0000-0000-000000000009', 'Português', '2026 · 2º semestre', 7, 2, 'Aprovado', now(), null, '10000000-0000-0000-0000-000000000002'),
            ('50000000-0000-0000-0000-000000000003', '30000000-0000-0000-0000-000000000003', '40000000-0000-0000-0000-000000000004', '20000000-0000-0000-0000-000000000010', 'Geografia', '2026 · 2º semestre', 9.2, 0, 'Devolvido', now(), 'Confira o total de faltas antes de reenviar.', '10000000-0000-0000-0000-000000000002'),
            ('50000000-0000-0000-0000-000000000004', '30000000-0000-0000-0000-000000000004', '40000000-0000-0000-0000-000000000003', '20000000-0000-0000-0000-000000000007', 'Ciências', '2026 · 2º semestre', 6.8, 3, 'Rascunho', null, null, '10000000-0000-0000-0000-000000000002')
        ON CONFLICT
            (id)
        DO NOTHING;
        """;
}
