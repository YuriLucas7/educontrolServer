using EduControl.Server.Repositories;
using EduControl.Server.Validations;

namespace EduControl.Server.Services;

public sealed class AccessService(UsuarioRepository usuarios)
{
    public async Task<IReadOnlySet<Guid>?> VisibleClasses(CurrentUser user, CancellationToken cancellationToken = default) =>
        user.IsDirector ? null : await usuarios.ObterTurmaIds(user.Id, cancellationToken);

    public async Task EnsureClass(CurrentUser user, Guid turmaId, CancellationToken cancellationToken = default)
    {
        if (user.IsDirector) return;
        var classes = await usuarios.ObterTurmaIds(user.Id, cancellationToken);

        if (!classes.Contains(turmaId))
            throw new ForbiddenException("Você não possui acesso a esta turma.");
    }

    public static void RequireDirector(CurrentUser user)
    {
        if (!user.IsDirector)
        {
            throw new ForbiddenException("Ação permitida apenas para a direção.");
        }
    }

    public static void RequireProfessor(CurrentUser user)
    {
        if (!user.IsProfessor)
        {
            throw new ForbiddenException("Ação permitida apenas para professores.");
        }
    }
}
