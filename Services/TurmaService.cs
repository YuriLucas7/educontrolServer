using EduControl.Server.Models;
using EduControl.Server.Repositories;
using EduControl.Server.Validations;
using Npgsql;

namespace EduControl.Server.Services;

public sealed class TurmaService(
    TurmaRepository repository,
    AccessService access,
    AuditoriaRepository auditoria) : BaseService
{
    public async Task<List<Turma>> Listar(CurrentUser user, CancellationToken cancellationToken = default) =>
        await repository.Listar(await access.VisibleClasses(user, cancellationToken), cancellationToken);

    public async Task<Turma> Obter(Guid id, CurrentUser user, CancellationToken cancellationToken = default)
    {
        var turma = await repository.Obter(id, cancellationToken)
            ?? throw new NotFoundException("Turma não encontrada.");

        await access.EnsureClass(user, id, cancellationToken);

        return turma;
    }

    public async Task<Guid> Criar(TurmaRequisicao request, Guid actorId, CancellationToken cancellationToken = default)
    {
        Validate(request);

        var turma = new Turma { Id = Guid.NewGuid(), Nome = request.Nome.Trim(), Ano = request.Ano, Identificador = request.Identificador.Trim().ToUpperInvariant(), Ativa = request.Ativa };

        try
        {
            await repository.Criar(turma, cancellationToken);
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            throw new ConflictException("Já existe uma turma com este nome.");
        }

        await auditoria.Registrar(actorId, "Turma", turma.Id, "Criada", cancellationToken: cancellationToken);

        return turma.Id;
    }

    public async Task Atualizar(Guid id, TurmaRequisicao request, Guid actorId, CancellationToken cancellationToken = default)
    {
        Validate(request);

        var turma = new Turma { Id = id, Nome = request.Nome.Trim(), Ano = request.Ano, Identificador = request.Identificador.Trim().ToUpperInvariant(), Ativa = request.Ativa };

        try
        {
            if (!await repository.Atualizar(turma, cancellationToken))
            {
                throw new NotFoundException("Turma não encontrada.");
            }
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            throw new ConflictException("Já existe uma turma com este nome.");
        }

        await auditoria.Registrar(actorId, "Turma", id, "Atualizada", cancellationToken: cancellationToken);
    }

    public async Task Excluir(Guid id, Guid actorId, CancellationToken cancellationToken = default)
    {
        try
        {
            if (!await repository.Excluir(id, cancellationToken))
            {
                throw new NotFoundException("Turma não encontrada.");
            }
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.ForeignKeyViolation)
        {
            throw new ConflictException("A turma possui usuários, alunos ou registros vinculados. Desative-a em vez de excluir.");
        }

        await auditoria.Registrar(actorId, "Turma", id, "Excluída", cancellationToken: cancellationToken);
    }

    private void Validate(TurmaRequisicao request)
    {
        if (string.IsNullOrWhiteSpace(request.Nome) || request.Nome.Trim().Length is < 2 or > 50)
        {
            AddError(nameof(request.Nome), "Informe um nome entre 2 e 50 caracteres.");
        }

        if (request.Ano is < 1 or > 12)
        {
            AddError(nameof(request.Ano), "Informe um ano entre 1 e 12.");
        }

        if (string.IsNullOrWhiteSpace(request.Identificador) || request.Identificador.Trim().Length is < 1 or > 10)
        {
            AddError(nameof(request.Identificador), "Informe um identificador válido.");
        }

        ThrowIfInvalid();
    }
}
