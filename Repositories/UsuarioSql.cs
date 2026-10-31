namespace EduControl.Server.Repositories;

internal static class UsuarioSql
{
    public const string DeleteUserClasses = """
        DELETE FROM
            usuario_turmas
        WHERE
            usuario_id = @id;
        """;

    public const string InsertUserClass = """
        INSERT INTO usuario_turmas
        (
            usuario_id,
            turma_id
        )
        VALUES
        (
            @usuario,
            @turma
        );
        """;
}
