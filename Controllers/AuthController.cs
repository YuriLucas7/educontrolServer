using System.Security.Claims;
using EduControl.Server.Models;
using EduControl.Server.Repositories;
using EduControl.Server.Services;
using EduControl.Server.Validations;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace EduControl.Server.Controllers;

public static class AuthController
{
    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/auth").WithTags("Autenticação");

        group.MapPost("/login", Login).RequireRateLimiting("login").AllowAnonymous()
            .WithSummary("Autentica um usuário");

        group.MapGet("/session", Session).RequireAuthorization()
            .WithSummary("Recupera a sessão atual");

        group.MapPost("/logout", async (HttpContext context) =>
        {
            await context.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);

            return Results.NoContent();
        }).RequireAuthorization()
            .WithSummary("Encerra a sessão atual");

        group.MapPut("/profile", UpdateProfile).RequireAuthorization()
            .WithSummary("Atualiza o perfil do usuário atual");

        group.MapPut("/password", UpdatePassword).RequireAuthorization()
            .WithSummary("Altera a senha do usuário atual");

        return app;
    }

    private static async Task<IResult> Login(LoginRequisicao request, HttpContext context, AuthService service, CancellationToken cancellationToken)
    {
        var user = await service.Authenticate(request, cancellationToken);
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Name, user.Nome),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim(ClaimTypes.Role, user.Cargo.ToString())
        };
        await context.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme)),
            new AuthenticationProperties
            {
                IsPersistent = true,
                AllowRefresh = true,
                ExpiresUtc = DateTimeOffset.UtcNow.AddDays(30)
            });

        return Results.Ok(new { user = await service.ToResponse(user, cancellationToken) });
    }

    private static async Task<IResult> Session(HttpContext context, UsuarioRepository repository, AuthService service, CancellationToken cancellationToken)
    {
        var current = new CurrentUser(context.User);
        var user = await repository.Obter(current.Id, cancellationToken);

        if (user is null || !user.Ativo)
        {
            throw new UnauthorizedException("Sessão inválida ou usuário inativo.");
        }

        return Results.Ok(new { user = await service.ToResponse(user, cancellationToken) });
    }

    private static async Task<IResult> UpdateProfile(
        PerfilAtualizacaoRequisicao request,
        HttpContext context,
        UsuarioService service,
        CancellationToken cancellationToken)
    {
        await service.AtualizarPerfil(new CurrentUser(context.User).Id, request, cancellationToken);

        return Results.Ok(new { message = "Perfil atualizado com sucesso." });
    }

    private static async Task<IResult> UpdatePassword(
        SenhaAtualizacaoRequisicao request,
        HttpContext context,
        UsuarioService service,
        CancellationToken cancellationToken)
    {
        await service.AtualizarSenha(new CurrentUser(context.User).Id, request, cancellationToken);

        return Results.Ok(new { message = "Senha alterada com sucesso." });
    }
}
