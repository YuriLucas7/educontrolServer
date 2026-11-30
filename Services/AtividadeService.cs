using EduControl.Server.Models;
using EduControl.Server.Repositories;
using EduControl.Server.Validations;
using Npgsql;

namespace EduControl.Server.Services;

public sealed class AtividadeService(
    AtividadeRepository repository,
    TurmaRepository turmas,
    AccessService access,
    NotificacaoRepository notificacoes,
    AuditoriaRepository auditoria) : BaseService
{
    public async Task<List<Atividade>> Listar(CurrentUser user, CancellationToken cancellationToken = default) =>
        await repository.Listar(await access.VisibleClasses(user, cancellationToken), cancellationToken);

    public async Task<Atividade> Obter(Guid id, CurrentUser user, CancellationToken cancellationToken = default)
    {
        var item = await repository.Obter(id, cancellationToken) ?? throw new NotFoundException("Atividade não encontrada.");

        await access.EnsureClass(user, item.TurmaId, cancellationToken);

        return item;
    }

    public async Task<Guid> Criar(AtividadeRequisicao request, CurrentUser user, CancellationToken cancellationToken = default)
    {
        AccessService.RequireProfessor(user);

        await Validate(request, user, cancellationToken);
        var item = Map(Guid.NewGuid(), request, user.Id);

        await repository.Criar(item, cancellationToken);
        await notificacoes.CriarParaCargo(CargoUsuario.Diretor, $"activity.created:{item.Id}", "Atividade criada", $"{item.Titulo} foi criada para avaliação.", cancellationToken);

        await auditoria.Registrar(user.Id, "Atividade", item.Id, "Criada", cancellationToken: cancellationToken);

        return item.Id;
    }

    public async Task Atualizar(Guid id, AtividadeRequisicao request, CurrentUser user, CancellationToken cancellationToken = default)
    {
        AccessService.RequireProfessor(user);
        var current = await Obter(id, user, cancellationToken);

        await Validate(request, user, cancellationToken);
        var item = Map(id, request, current.CriadaPor);
        item.Status = current.Status;

        if (!await repository.Atualizar(item, user.Id, cancellationToken))
        {
            throw new ForbiddenException("Somente o professor que criou a atividade pode editá-la.");
        }

        await auditoria.Registrar(user.Id, "Atividade", id, "Atualizada", cancellationToken: cancellationToken);
    }

    public async Task Revisar(Guid id, StatusAtividade status, CurrentUser user, CancellationToken cancellationToken = default)
    {
        AccessService.RequireDirector(user);

        if (status is not (StatusAtividade.Aprovada or StatusAtividade.Recusada))
            throw new ValidationException([new ValidationError(nameof(status), "Status de revisão inválido.")]);

        if (!await repository.AtualizarStatus(id, status, cancellationToken))
            throw new ConflictException("A atividade não existe ou já foi revisada.");

        await auditoria.Registrar(user.Id, "Atividade", id, status.ToString(), cancellationToken: cancellationToken);
    }

    public async Task Excluir(Guid id, CurrentUser user, CancellationToken cancellationToken = default)
    {
        AccessService.RequireProfessor(user);
        var current = await Obter(id, user, cancellationToken);

        await access.EnsureClass(user, current.TurmaId, cancellationToken);

        try
        {
            if (!await repository.Excluir(id, user.Id, cancellationToken))
            {
                throw new ForbiddenException("Somente o professor que criou a atividade pode excluí-la.");
            }
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.ForeignKeyViolation)
        {
            throw new ConflictException("A atividade possui lançamentos vinculados e não pode ser excluída.");
        }

        await auditoria.Registrar(user.Id, "Atividade", id, "Excluída", cancellationToken: cancellationToken);
    }

    private async Task Validate(AtividadeRequisicao request, CurrentUser user, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Titulo) || request.Titulo.Trim().Length is < 3 or > 120)
        {
            AddError(nameof(request.Titulo), "Informe um título entre 3 e 120 caracteres.");
        }

        if (string.IsNullOrWhiteSpace(request.Disciplina) || request.Disciplina.Trim().Length is < 2 or > 80)
        {
            AddError(nameof(request.Disciplina), "Informe uma disciplina válida.");
        }

        if (string.IsNullOrWhiteSpace(request.Periodo) || request.Periodo.Trim().Length > 50)
        {
            AddError(nameof(request.Periodo), "Informe um período letivo com até 50 caracteres.");
        }

        if (request.Prazo == default)
        {
            AddError(nameof(request.Prazo), "Informe um prazo válido.");
        }

        if (!string.IsNullOrWhiteSpace(request.Icone) && request.Icone.Length > 12)
        {
            AddError(nameof(request.Icone), "O ícone deve ter no máximo 12 caracteres.");
        }

        if (!string.IsNullOrWhiteSpace(request.Tom) && request.Tom.Length > 30)
        {
            AddError(nameof(request.Tom), "O tom deve ter no máximo 30 caracteres.");
        }

        if (await turmas.Obter(request.TurmaId, cancellationToken) is null)
        {
            AddError(nameof(request.TurmaId), "Turma não encontrada.");
        }

        ThrowIfInvalid();
        await access.EnsureClass(user, request.TurmaId, cancellationToken);
    }

    private static Atividade Map(Guid id, AtividadeRequisicao request, Guid userId) => new()
    {
        Id = id,
        Titulo = request.Titulo.Trim(),
        Disciplina = request.Disciplina.Trim(),
        TurmaId = request.TurmaId,
        Periodo = request.Periodo.Trim(),
        AvaliacaoObrigatoria = request.AvaliacaoObrigatoria,
        Prazo = request.Prazo,
        Status = StatusAtividade.Pendente,
        Icone = string.IsNullOrWhiteSpace(request.Icone) ? "✳" : request.Icone,
        Tom = string.IsNullOrWhiteSpace(request.Tom) ? "lavender" : request.Tom,
        CriadaPor = userId
    };
}
