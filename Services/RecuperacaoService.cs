using EduControl.Server.Models;
using EduControl.Server.Repositories;

namespace EduControl.Server.Services;

public sealed class RecuperacaoService(
    RecuperacaoRepository repository,
    AlunoRepository alunos,
    AccessService access,
    AuditoriaRepository auditoria) : BaseService
{
    public async Task<List<Recuperacao>> Listar(CurrentUser user, CancellationToken cancellationToken = default) =>
        await repository.Listar(await access.VisibleClasses(user, cancellationToken), cancellationToken);

    public async Task<Guid> Salvar(RecuperacaoRequisicao request, CurrentUser user, CancellationToken cancellationToken = default)
    {
        AccessService.RequireProfessor(user);

        if (request.Nota is < 0 or > 10)
        {
            AddError(nameof(request.Nota), "Informe uma nota entre 0 e 10.");
        }

        if (string.IsNullOrWhiteSpace(request.Disciplina) || request.Disciplina.Trim().Length > 80)
        {
            AddError(nameof(request.Disciplina), "Informe uma disciplina com até 80 caracteres.");
        }

        if (string.IsNullOrWhiteSpace(request.Periodo) || request.Periodo.Trim().Length > 50)
        {
            AddError(nameof(request.Periodo), "Informe um período com até 50 caracteres.");
        }
        var aluno = await alunos.Obter(request.AlunoId, cancellationToken);

        if (aluno is null || aluno.TurmaId != request.TurmaId)
        {
            AddError(nameof(request.AlunoId), "Aluno ou turma inválidos.");
        }

        ThrowIfInvalid();
        await access.EnsureClass(user, request.TurmaId, cancellationToken);
        var item = new Recuperacao
        {
            Id = Guid.NewGuid(),
            AlunoId = request.AlunoId,
            TurmaId = request.TurmaId,
            Disciplina = request.Disciplina.Trim(),
            Periodo = request.Periodo.Trim(),
            Nota = request.Nota
        };
        var id = await repository.Salvar(item, user.Id, cancellationToken);

        await auditoria.Registrar(user.Id, "Recuperacao", id, "Salva", cancellationToken: cancellationToken);

        return id;
    }
}
