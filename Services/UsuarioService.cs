using System.ComponentModel.DataAnnotations;
using EduControl.Server.Models;
using EduControl.Server.Repositories;
using EduControl.Server.Validations;
using Microsoft.AspNetCore.Identity;
using Npgsql;

namespace EduControl.Server.Services;

public sealed class UsuarioService(
    UsuarioRepository repository,
    AuthService auth,
    IPasswordHasher<Usuario> passwordHasher,
    AuditoriaRepository auditoria) : BaseService
{
    private static readonly HashSet<string> SexosValidos =
        ["feminino", "masculino", "nao-binario", "prefiro-nao-informar"];

    public async Task<List<UsuarioResposta>> Listar(CancellationToken cancellationToken = default)
    {
        var users = await repository.Listar(cancellationToken);
        var result = new List<UsuarioResposta>();
        foreach (var user in users) result.Add(await auth.ToResponse(user, cancellationToken));

        return result;
    }

    public async Task<UsuarioResposta> Obter(Guid id, CancellationToken cancellationToken = default)
    {
        var user = await repository.Obter(id, cancellationToken)
            ?? throw new NotFoundException("Usuário não encontrado.");

        return await auth.ToResponse(user, cancellationToken);
    }

    public async Task<Guid> Criar(UsuarioCriacaoRequisicao request, Guid actorId, CancellationToken cancellationToken = default)
    {
        Validate(request.Email, request.Nome, request.Senha, request.Cargo, request.TurmaIds);

        var user = new Usuario
        {
            Id = Guid.NewGuid(),
            Email = request.Email.Trim().ToLowerInvariant(),
            Nome = request.Nome.Trim(),
            Cargo = request.Cargo
        };
        user.SenhaHash = passwordHasher.HashPassword(user, request.Senha);

        try
        {
            await repository.Criar(user, request.TurmaIds ?? [], cancellationToken);
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            throw new ConflictException("Já existe um usuário com este e-mail.");
        }

        await auditoria.Registrar(actorId, "Usuario", user.Id, "Criado", new { user.Email, user.Cargo }, cancellationToken);

        return user.Id;
    }

    public async Task Atualizar(Guid id, UsuarioAtualizacaoRequisicao request, Guid actorId, CancellationToken cancellationToken = default)
    {
        Validate("usuario@valido.local", request.Nome, "12345678", request.Cargo, request.TurmaIds);

        if (!await repository.Atualizar(id, request.Nome.Trim(), request.Cargo, request.Ativo, request.TurmaIds ?? [], cancellationToken))
            throw new NotFoundException("Usuário não encontrado.");

        await auditoria.Registrar(actorId, "Usuario", id, "Atualizado", new { request.Cargo, request.Ativo }, cancellationToken);
    }

    public async Task AtualizarPerfil(Guid id, PerfilAtualizacaoRequisicao request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Nome) || request.Nome.Trim().Length is < 3 or > 100)
        {
            AddError(nameof(request.Nome), "Informe um nome entre 3 e 100 caracteres.");
        }

        if (request.DataNascimento > DateOnly.FromDateTime(DateTime.Today))
        {
            AddError(nameof(request.DataNascimento), "A data de nascimento não pode ser futura.");
        }

        if (request.Sexo is not null && !SexosValidos.Contains(request.Sexo))
        {
            AddError(nameof(request.Sexo), "Informe uma opção válida para sexo.");
        }

        ThrowIfInvalid();

        if (!await repository.AtualizarPerfil(id, request.Nome.Trim(), request.Sexo, request.DataNascimento, cancellationToken))
            throw new NotFoundException("Usuário não encontrado.");
    }

    public async Task AtualizarSenha(Guid id, SenhaAtualizacaoRequisicao request, CancellationToken cancellationToken = default)
    {
        var user = await repository.Obter(id, cancellationToken)
            ?? throw new NotFoundException("Usuário não encontrado.");

        if (string.IsNullOrWhiteSpace(request.SenhaAtual) ||
            passwordHasher.VerifyHashedPassword(user, user.SenhaHash, request.SenhaAtual) == PasswordVerificationResult.Failed)
        {
            AddError(nameof(request.SenhaAtual), "A senha atual está incorreta.");
        }

        if (string.IsNullOrWhiteSpace(request.NovaSenha) || request.NovaSenha.Length is < 8 or > 128)
        {
            AddError(nameof(request.NovaSenha), "A nova senha deve ter entre 8 e 128 caracteres.");
        }

        if (request.NovaSenha == request.SenhaAtual)
        {
            AddError(nameof(request.NovaSenha), "A nova senha deve ser diferente da senha atual.");
        }

        ThrowIfInvalid();
        var newHash = passwordHasher.HashPassword(user, request.NovaSenha);

        if (!await repository.AtualizarSenha(id, newHash, cancellationToken))
            throw new NotFoundException("Usuário não encontrado.");

        await auditoria.Registrar(id, "Usuario", id, "Senha alterada", cancellationToken: cancellationToken);
    }

    public async Task Excluir(Guid id, Guid actorId, CancellationToken cancellationToken = default)
    {
        if (id == actorId)
        {
            throw new ConflictException("Você não pode excluir a própria conta.");
        }

        try
        {
            if (!await repository.Excluir(id, cancellationToken))
            {
                throw new NotFoundException("Usuário não encontrado.");
            }
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.ForeignKeyViolation)
        {
            throw new ConflictException("O usuário possui registros vinculados e não pode ser excluído. Desative-o.");
        }

        await auditoria.Registrar(actorId, "Usuario", id, "Excluído", cancellationToken: cancellationToken);
    }

    private void Validate(string? email, string? nome, string? senha, CargoUsuario cargo, IReadOnlyList<Guid>? turmaIds)
    {
        if (string.IsNullOrWhiteSpace(email) || !new EmailAddressAttribute().IsValid(email))
        {
            AddError(nameof(email), "Informe um e-mail válido.");
        }

        if (string.IsNullOrWhiteSpace(nome) || nome.Trim().Length is < 3 or > 100)
        {
            AddError(nameof(nome), "Informe um nome entre 3 e 100 caracteres.");
        }

        if (string.IsNullOrEmpty(senha) || senha.Length < 8)
        {
            AddError(nameof(senha), "A senha deve ter pelo menos 8 caracteres.");
        }

        if (!Enum.IsDefined(cargo))
        {
            AddError(nameof(cargo), "Informe um cargo válido.");
        }

        if (cargo == CargoUsuario.Professor && (turmaIds is null || turmaIds.Count == 0))
        {
            AddError(nameof(turmaIds), "Associe ao menos uma turma ao professor.");
        }

        ThrowIfInvalid();
    }
}
