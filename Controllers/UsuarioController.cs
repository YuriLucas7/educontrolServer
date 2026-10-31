using EduControl.Server.Models;
using EduControl.Server.Services;

namespace EduControl.Server.Controllers;

public static class UsuarioController
{
    public static IEndpointRouteBuilder MapUsuarioEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/users").WithTags("Usuários").RequireAuthorization("Director");

        group.MapGet("/", async (UsuarioService service, CancellationToken ct) => Results.Ok(await service.Listar(ct)));

        group.MapGet("/{id:guid}", async (Guid id, UsuarioService service, CancellationToken ct) => Results.Ok(await service.Obter(id, ct)));

        group.MapPost("/", async (UsuarioCriacaoRequisicao request, HttpContext context, UsuarioService service, CancellationToken ct) =>
        {
            var id = await service.Criar(request, new CurrentUser(context.User).Id, ct);

            return Results.Created($"/api/users/{id}", new { id });
        });

        group.MapPut("/{id:guid}", async (Guid id, UsuarioAtualizacaoRequisicao request, HttpContext context, UsuarioService service, CancellationToken ct) =>
        {
            await service.Atualizar(id, request, new CurrentUser(context.User).Id, ct);

            return Results.NoContent();
        });

        group.MapDelete("/{id:guid}", async (Guid id, HttpContext context, UsuarioService service, CancellationToken ct) =>
        {
            await service.Excluir(id, new CurrentUser(context.User).Id, ct);

            return Results.NoContent();
        });

        return app;
    }
}
