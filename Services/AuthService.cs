using EduControl.Server.Models;
using EduControl.Server.Repositories;
using EduControl.Server.Validations;
using Microsoft.AspNetCore.Identity;

namespace EduControl.Server.Services;

public sealed class AuthService(
    UsuarioRepository usuarios,
    IPasswordHasher<Usuario> passwordHasher)
{
    public async Task<Usuario> Authenticate(LoginRequisicao request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
            throw new UnauthorizedException("E-mail ou senha incorretos.");

        var email = request.Email.Trim().ToLowerInvariant();
        var user = await usuarios.ObterPorEmail(email, cancellationToken);

        if (user is null || !user.Ativo ||
            passwordHasher.VerifyHashedPassword(user, user.SenhaHash, request.Password) == PasswordVerificationResult.Failed)
            throw new UnauthorizedException("E-mail ou senha incorretos.");

        return user;
    }

    public async Task<UsuarioResposta> ToResponse(Usuario user, CancellationToken cancellationToken = default)
    {
        var classes = await usuarios.ObterTurmas(user.Id, cancellationToken);
        var permissions = user.Cargo == CargoUsuario.Diretor
            ? new[] { "grades:approve", "grades:reopen" }
            : Array.Empty<string>();

        return new UsuarioResposta(
            user.Id, user.Email, user.Nome, user.Cargo.ToString(), permissions,
            classes, user.Sexo, user.DataNascimento, user.Ativo);
    }
}
