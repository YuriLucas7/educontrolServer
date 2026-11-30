using System.ComponentModel.DataAnnotations;
using EduControl.Server.Models;
using EduControl.Server.Repositories;
using EduControl.Server.Validations;
using Npgsql;

namespace EduControl.Server.Services;

public sealed class AlunoService(
    AlunoRepository repository,
    TurmaRepository turmas,
    AccessService access,
    AuditoriaRepository auditoria) : BaseService
{
    private static readonly HashSet<string> SexosValidos =
        ["feminino", "masculino", "outro", "prefiro-nao-informar"];

    public async Task<List<Aluno>> Listar(CurrentUser user, CancellationToken cancellationToken = default) =>
        await repository.Listar(await access.VisibleClasses(user, cancellationToken), cancellationToken);

    public async Task<Aluno> Obter(Guid id, CurrentUser user, CancellationToken cancellationToken = default)
    {
        var aluno = await repository.Obter(id, cancellationToken) ?? throw new NotFoundException("Aluno não encontrado.");

        await access.EnsureClass(user, aluno.TurmaId, cancellationToken);

        return aluno;
    }

    public async Task<Guid> Criar(AlunoRequisicao request, CurrentUser user, CancellationToken cancellationToken = default)
    {
        AccessService.RequireDirector(user);

        await Validate(request, null, cancellationToken);
        var aluno = Map(Guid.NewGuid(), request);

        try
        {
            await repository.Criar(aluno, cancellationToken);
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            throw new ConflictException("Já existe um aluno com este e-mail.");
        }

        await auditoria.Registrar(user.Id, "Aluno", aluno.Id, "Criado", cancellationToken: cancellationToken);

        return aluno.Id;
    }

    public async Task Atualizar(Guid id, AlunoRequisicao request, CurrentUser user, CancellationToken cancellationToken = default)
    {
        AccessService.RequireDirector(user);

        await Validate(request, id, cancellationToken);

        try
        {
            if (!await repository.Atualizar(Map(id, request), cancellationToken))
            {
                throw new NotFoundException("Aluno não encontrado.");
            }
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            throw new ConflictException("Já existe um aluno com este e-mail.");
        }

        await auditoria.Registrar(user.Id, "Aluno", id, "Atualizado", cancellationToken: cancellationToken);
    }

    public async Task Excluir(Guid id, CurrentUser user, CancellationToken cancellationToken = default)
    {
        AccessService.RequireDirector(user);

        try
        {
            if (!await repository.Excluir(id, cancellationToken))
            {
                throw new NotFoundException("Aluno não encontrado.");
            }
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.ForeignKeyViolation)
        {
            throw new ConflictException("O aluno possui lançamentos vinculados e não pode ser excluído.");
        }

        await auditoria.Registrar(user.Id, "Aluno", id, "Excluído", cancellationToken: cancellationToken);
    }

    private async Task Validate(AlunoRequisicao request, Guid? id, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Nome) || request.Nome.Trim().Length is < 3 or > 100)
        {
            AddError(nameof(request.Nome), "Informe um nome entre 3 e 100 caracteres.");
        }

        if (string.IsNullOrWhiteSpace(request.Email) || !new EmailAddressAttribute().IsValid(request.Email))
        {
            AddError(nameof(request.Email), "Informe um e-mail válido.");
        }

        if (request.DataNascimento > DateOnly.FromDateTime(DateTime.Today))
        {
            AddError(nameof(request.DataNascimento), "A data de nascimento não pode ser futura.");
        }

        if (request.Sexo is not null && !SexosValidos.Contains(request.Sexo))
        {
            AddError(nameof(request.Sexo), "Informe uma opção válida para sexo.");
        }

        if (!string.IsNullOrWhiteSpace(request.Cor) && request.Cor.Trim().Length > 30)
        {
            AddError(nameof(request.Cor), "A cor deve ter no máximo 30 caracteres.");
        }

        if (await turmas.Obter(request.TurmaId, cancellationToken) is null)
        {
            AddError(nameof(request.TurmaId), "Turma não encontrada.");
        }

        if (await repository.EmailExiste(request.Email.Trim(), id, cancellationToken))
        {
            AddError(nameof(request.Email), "Já existe um aluno com este e-mail.");
        }

        ThrowIfInvalid();
    }

    private static Aluno Map(Guid id, AlunoRequisicao request) => new()
    {
        Id = id,
        Nome = request.Nome.Trim(),
        Email = request.Email.Trim().ToLowerInvariant(),
        TurmaId = request.TurmaId,
        DataNascimento = request.DataNascimento,
        Sexo = request.Sexo,
        Cor = string.IsNullOrWhiteSpace(request.Cor) ? "blue" : request.Cor.Trim()
    };
}
