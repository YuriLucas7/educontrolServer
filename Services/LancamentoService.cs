using EduControl.Server.Models;
using EduControl.Server.Repositories;
using EduControl.Server.Validations;
using Npgsql;

namespace EduControl.Server.Services;

public sealed class LancamentoService(
    LancamentoRepository repository,
    AlunoRepository alunos,
    AtividadeRepository atividades,
    AccessService access,
    NotificacaoRepository notificacoes,
    AuditoriaRepository auditoria) : BaseService
{
    public async Task<List<Lancamento>> Listar(CurrentUser user, CancellationToken cancellationToken = default) =>
        await repository.Listar(await access.VisibleClasses(user, cancellationToken), cancellationToken);

    public async Task<Lancamento> Obter(Guid id, CurrentUser user, CancellationToken cancellationToken = default)
    {
        var item = await repository.Obter(id, cancellationToken) ?? throw new NotFoundException("Lançamento não encontrado.");

        await access.EnsureClass(user, item.TurmaId, cancellationToken);

        return item;
    }

    public async Task<Guid> Criar(LancamentoRequisicao request, CurrentUser user, CancellationToken cancellationToken = default)
    {
        AccessService.RequireProfessor(user);
        var item = await Build(Guid.NewGuid(), request, user, cancellationToken);

        try
        {
            await repository.Criar(item, user.Id, cancellationToken);
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            throw new ConflictException(item.Tipo == TipoLancamento.Frequencia
                ? "A frequência deste aluno já foi registrada para a disciplina e data informadas."
                : "O aluno já possui uma nota para esta avaliação e período.");
        }

        if (item.Status == StatusLancamento.Pendente)
            await NotifySubmitted(item, cancellationToken);

        await auditoria.Registrar(user.Id, "Lancamento", item.Id, "Criado", new { item.Status }, cancellationToken);

        return item.Id;
    }

    public async Task Atualizar(Guid id, LancamentoRequisicao request, CurrentUser user, CancellationToken cancellationToken = default)
    {
        AccessService.RequireProfessor(user);

        var current = await Obter(id, user, cancellationToken);
        EnsureOwner(current, user);
        var item = await Build(id, request, user, cancellationToken);

        if (!await repository.Atualizar(item, user.Id, cancellationToken))
            throw new ConflictException("Somente lançamentos em rascunho ou devolvidos podem ser editados.");

        if (item.Status == StatusLancamento.Pendente)
            await NotifySubmitted(item, cancellationToken);

        await auditoria.Registrar(user.Id, "Lancamento", id, "Atualizado", new { item.Status }, cancellationToken);
    }

    public async Task Enviar(Guid id, CurrentUser user, CancellationToken cancellationToken = default)
    {
        AccessService.RequireProfessor(user);
        var item = await Obter(id, user, cancellationToken);
        EnsureOwner(item, user);

        if (!await repository.Enviar(id, user.Id, cancellationToken))
            throw new ConflictException("Somente lançamentos em rascunho ou devolvidos podem ser enviados.");
        await NotifySubmitted(item, cancellationToken);

        await auditoria.Registrar(user.Id, "Lancamento", id, "Enviado", cancellationToken: cancellationToken);
    }

    public async Task Aprovar(Guid id, CurrentUser user, CancellationToken cancellationToken = default)
    {
        AccessService.RequireDirector(user);

        if (!await repository.Aprovar(id, user.Id, cancellationToken))
            throw new ConflictException("O lançamento não existe ou não está pendente.");
        await NotifyTeachers(id, "Lançamento aprovado", cancellationToken);

        await auditoria.Registrar(user.Id, "Lancamento", id, "Aprovado", cancellationToken: cancellationToken);
    }

    public async Task Devolver(Guid id, string justificativa, CurrentUser user, CancellationToken cancellationToken = default)
    {
        AccessService.RequireDirector(user);
        ValidateReason(justificativa);

        if (!await repository.Devolver(id, user.Id, justificativa.Trim(), cancellationToken))
            throw new ConflictException("O lançamento não existe ou não está pendente.");
        await NotifyTeachers(id, $"Lançamento devolvido: {justificativa.Trim()}", cancellationToken);

        await auditoria.Registrar(user.Id, "Lancamento", id, "Devolvido", new { justificativa }, cancellationToken);
    }

    public async Task Reabrir(Guid id, string justificativa, CurrentUser user, CancellationToken cancellationToken = default)
    {
        AccessService.RequireDirector(user);
        ValidateReason(justificativa);

        if (!await repository.Reabrir(id, user.Id, justificativa.Trim(), cancellationToken))
            throw new ConflictException("O lançamento não existe ou não está aprovado.");
        await NotifyTeachers(id, "Lançamento reaberto", cancellationToken);

        await auditoria.Registrar(user.Id, "Lancamento", id, "Reaberto", new { justificativa }, cancellationToken);
    }

    public async Task Excluir(Guid id, CurrentUser user, CancellationToken cancellationToken = default)
    {
        AccessService.RequireProfessor(user);

        var item = await Obter(id, user, cancellationToken);
        EnsureOwner(item, user);

        if (!await repository.Excluir(id, user.Id, cancellationToken))
            throw new ConflictException("Somente lançamentos em rascunho podem ser excluídos.");

        await auditoria.Registrar(user.Id, "Lancamento", id, "Excluído", cancellationToken: cancellationToken);
    }

    private async Task<Lancamento> Build(Guid id, LancamentoRequisicao request, CurrentUser user, CancellationToken cancellationToken)
    {
        if (request.Faltas < 0)
        {
            AddError(nameof(request.Faltas), "A quantidade de faltas não pode ser negativa.");
        }

        if (request.Status is not (StatusLancamento.Rascunho or StatusLancamento.Pendente))
            AddError(nameof(request.Status), "O professor pode salvar como rascunho ou enviar como pendente.");
        var aluno = await alunos.Obter(request.AlunoId, cancellationToken);

        if (aluno is null)
        {
            AddError(nameof(request.AlunoId), "Aluno não encontrado.");
        }

        ThrowIfInvalid();
        await access.EnsureClass(user, aluno!.TurmaId, cancellationToken);

        if (request.Tipo == TipoLancamento.Frequencia)
        {
            if (request.Faltas is < 1 or > 20)
                AddError(nameof(request.Faltas), "Informe entre 1 e 20 faltas para a aula.");
            if (request.DataAula is null)
                AddError(nameof(request.DataAula), "Informe a data da aula.");
            if (string.IsNullOrWhiteSpace(request.Disciplina) || request.Disciplina.Trim().Length > 80)
                AddError(nameof(request.Disciplina), "Informe uma disciplina válida.");
            if (string.IsNullOrWhiteSpace(request.Periodo) || request.Periodo.Trim().Length > 50)
                AddError(nameof(request.Periodo), "Informe o período letivo.");

            ThrowIfInvalid();
            return new Lancamento
            {
                Id = id,
                AlunoId = aluno.Id,
                TurmaId = aluno.TurmaId,
                Disciplina = request.Disciplina!.Trim(),
                Periodo = request.Periodo!.Trim(),
                Faltas = request.Faltas,
                Tipo = TipoLancamento.Frequencia,
                DataAula = request.DataAula,
                Status = request.Status
            };
        }

        if (request.Nota is null or < 0 or > 10)
            AddError(nameof(request.Nota), "Informe uma nota entre 0 e 10.");
        if (request.AtividadeId is null)
            AddError(nameof(request.AtividadeId), "Selecione uma atividade.");

        Atividade? atividade = request.AtividadeId is null
            ? null
            : await atividades.Obter(request.AtividadeId.Value, cancellationToken);
        if (atividade is null)
            AddError(nameof(request.AtividadeId), "Atividade não encontrada.");
        if (atividade is not null && aluno.TurmaId != atividade.TurmaId)
            AddError(nameof(request.AtividadeId), "A atividade e o aluno devem pertencer à mesma turma.");

        ThrowIfInvalid();
        return new Lancamento
        {
            Id = id,
            AlunoId = aluno.Id,
            AtividadeId = atividade!.Id,
            TurmaId = aluno.TurmaId,
            Disciplina = atividade.Disciplina,
            Periodo = atividade.Periodo,
            Nota = request.Nota,
            Faltas = 0,
            Tipo = TipoLancamento.Avaliacao,
            Status = request.Status
        };
    }

    private void ValidateReason(string reason)
    {
        if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length is < 8 or > 500)
            AddError(nameof(reason), "A justificativa deve ter entre 8 e 500 caracteres.");

        ThrowIfInvalid();
    }

    private static void EnsureOwner(Lancamento item, CurrentUser user)
    {
        if (item.CriadoPor != user.Id)
            throw new ForbiddenException("Somente o professor responsável pode alterar este lançamento.");
    }

    private Task NotifySubmitted(Lancamento item, CancellationToken cancellationToken) =>
        notificacoes.CriarParaCargo(CargoUsuario.Diretor, $"grade.submitted:{item.Id}:{DateTimeOffset.UtcNow:O}",
            "Lançamento enviado para aprovação", $"{item.Disciplina} · {item.Periodo}.", cancellationToken);

    private Task NotifyTeachers(Guid id, string message, CancellationToken cancellationToken) =>
        notificacoes.CriarParaResponsavelDoLancamento(id, $"grade.reviewed:{id}:{DateTimeOffset.UtcNow:O}",
            "Revisão de lançamento", message, cancellationToken);
}
